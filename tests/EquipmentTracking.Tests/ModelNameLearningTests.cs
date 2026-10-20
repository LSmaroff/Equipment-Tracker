using EquipmentTracking.App.Infrastructure;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.ViewModels;
using Microsoft.Data.Sqlite;
using static EquipmentTracking.App.Services.ModelNameResolver;

namespace EquipmentTracking.Tests;

public sealed class ModelNameLearningTests
{
    private static readonly DateTimeOffset Older = new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Newer = new(2026, 10, 1, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("a4th1av")]
    [InlineData("A4TH-1AV")]
    [InlineData(" A4TH 1AV ")]
    [InlineData("A4TH.1AV")]
    public void PartNumberKey_IgnoresCaseSpacingAndPunctuation(string variant)
    {
        Assert.True(PartNumberKey.SameKey("A4TH1AV", variant));
        Assert.False(PartNumberKey.SameKey("A4TH1AV", "A4TH1AW"));
        Assert.False(PartNumberKey.SameKey("", " - "));
    }

    [Fact]
    public void PartNumberKey_BaseDropsOptionSuffixOnly()
    {
        Assert.Equal("A4TH1AV", PartNumberKey.Base("A4TH1AV#ABA"));
        Assert.Equal("A4TH1AV", PartNumberKey.Base("a4th-1av"));
        Assert.Equal("ABC", PartNumberKey.Base("#ABC"));
    }

    [Fact]
    public void Resolve_PrefersCatalogByKeyThenConsistentHistory()
    {
        var catalog = new[]
        {
            new CatalogMapping("A4TH1AV", "HP EliteBook 645", Older),
            new CatalogMapping("a4th-1av", "HP EliteBook 645 G9", Newer)
        };
        Assert.Equal("HP EliteBook 645 G9", Resolve("A4TH 1AV", catalog, []));

        var history = new[] { new HistoryMapping("DELL-7420", "Dell Latitude 7420"), new HistoryMapping("dell7420", "dell latitude 7420") };
        Assert.Equal("Dell Latitude 7420", Resolve("DELL 7420", [], history));
    }

    [Fact]
    public void Resolve_RefusesConflictingHistoryAndPrefixGuesses()
    {
        var history = new[] { new HistoryMapping("X-100", "Model One"), new HistoryMapping("X100", "Model Two") };
        Assert.Null(Resolve("X100", [], history));

        // A shared prefix is never enough.
        var catalog = new[] { new CatalogMapping("20U9S0X100", "ThinkPad X13", Newer) };
        Assert.Null(Resolve("20U9S0X200", catalog, []));
        Assert.Null(Resolve("20U9", catalog, []));
    }

    [Fact]
    public void Resolve_IgnoresLegacyRowsWhoseModelIsThePartNumber()
    {
        // Schema-5 migration and pre-v5 journals left Model == PartNumber.
        var legacy = new[] { new HistoryMapping("A4TH1AV#ABA", "A4TH1AV#ABA"), new HistoryMapping("LEGACY-9", "legacy9") };
        Assert.Null(Resolve("A4TH1AV#ABA", [], legacy));
        Assert.Null(Resolve("a4th-1av#aba", [], legacy));
        Assert.Null(Resolve("A4TH1AV#ABU", [], legacy));
        Assert.Null(Resolve("LEGACY 9", [], legacy));

        // A real model alongside the legacy row is still found.
        var mixed = legacy.Append(new HistoryMapping("A4TH1AV", "HP EliteBook 645")).ToArray();
        Assert.Equal("HP EliteBook 645", Resolve("A4TH1AV#ABA", [], mixed));
    }

    [Fact]
    public void Resolve_OptionSuffixFallsBackToBasePartOnlyWhenUnambiguous()
    {
        var catalog = new[] { new CatalogMapping("A4TH1AV", "HP EliteBook 645", Older) };
        Assert.Equal("HP EliteBook 645", Resolve("A4TH1AV#ABA", catalog, []));

        var conflicting = new[] { new HistoryMapping("A4TH1AV#ABB", "Some Other Model") };
        Assert.Null(Resolve("A4TH1AV#ABA", catalog, conflicting));
    }

    [Fact]
    public async Task Database_ResolvesVariantsFromCatalogAndSavedDevices()
    {
        SQLitePCL.Batteries_V2.Init();
        var folder = CreateTemporaryFolder();
        try
        {
            var paths = new AppPaths(folder);
            var logger = new FileLogger(paths);
            var database = new DatabaseService(paths, logger, new BackupService(paths, logger));
            await database.InitializeAsync(createAutomaticBackup: false);
            await database.UpsertModelCatalogEntryAsync("A4TH1AV", "HP EliteBook 645");
            Assert.True(await database.InsertTransactionAsync(BuildTransaction("TX-LEARN-1", "SN-L1", "DELL-7420", "Dell Latitude 7420")));

            Assert.Equal("HP EliteBook 645", await database.ResolveModelNameAsync("a4th1av"));
            Assert.Equal("HP EliteBook 645", await database.ResolveModelNameAsync("A4TH-1AV"));
            Assert.Equal("HP EliteBook 645", await database.ResolveModelNameAsync("A4TH1AV#ABA"));
            Assert.Equal("Dell Latitude 7420", await database.ResolveModelNameAsync("dell 7420"));
            Assert.Null(await database.ResolveModelNameAsync("UNKNOWN-1"));

            // A legacy device whose Model holds its part number never becomes a "model".
            Assert.True(await database.InsertTransactionAsync(BuildTransaction("TX-LEARN-2", "SN-L2", "OLD-PART#ABA", "OLD-PART#ABA")));
            Assert.Null(await database.ResolveModelNameAsync("old-part#aba"));
            Assert.Null(await database.ResolveModelNameAsync("OLD-PART#ABU"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            DeleteTemporaryFolder(folder);
        }
    }

    [Fact]
    public async Task Intake_ReusesAndBackfillsModelsForTheSamePartWithinOneIntake()
    {
        SQLitePCL.Batteries_V2.Init();
        var folder = CreateTemporaryFolder();
        try
        {
            var paths = new AppPaths(folder);
            var logger = new FileLogger(paths);
            var database = new DatabaseService(paths, logger, new BackupService(paths, logger));
            await database.InitializeAsync(createAutomaticBackup: false);
            var settings = new SettingsService(paths, logger);
            await settings.LoadAsync();
            using var journals = new WorkflowJournalService(paths, logger);
            var excel = new ExcelExportService(database, settings, logger);
            var workflow = new TransactionWorkflowService(paths, settings, new PdfFormService(logger),
                new SignatureExtractionService(new CertificateNameParser(), logger), database, excel,
                new FileNameService(), journals, logger);
            var printJobs = new PrintJobService(paths, logger);
            var parser = new BarcodeParser();
            var intake = new IntakeViewModel(workflow, new CacCertificateService(new CertificateNameParser(), logger),
                parser, new DeviceRecognitionService(database, parser, new KnownDeviceCatalog()),
                new AdobeService(settings, logger), settings, database, excel, new StatusService(), logger,
                new TransactionDocumentService(database, settings, printJobs), printJobs);

            intake.StartTransactionCommand.Execute(null);
            await WaitUntilAsync(() => intake.CanEnterDevices);

            // Device 1: unknown part, no model yet.
            var first = intake.DeviceEntries[0];
            first.PartNumber = "SYN-9XX";
            first.SerialNumber = "SN-SESSION-1";
            Assert.True(await intake.CommitOrUpdateEntryAsync(first));
            Assert.Equal(string.Empty, first.CommittedDevice!.Model);

            // Device 2: same part written differently, model typed -> device 1 is backfilled.
            var second = intake.DeviceEntries[1];
            second.PartNumber = "syn9xx";
            second.SerialNumber = "SN-SESSION-2";
            second.ModelName = "Synthetic Book 9";
            Assert.True(await intake.CommitOrUpdateEntryAsync(second));
            Assert.Equal("Synthetic Book 9", first.CommittedDevice.Model);
            Assert.Equal("Synthetic Book 9", first.ModelName);

            // Device 3: same part, no model typed -> reuses the model from this intake.
            var third = intake.DeviceEntries[2];
            third.PartNumber = "SYN-9XX";
            third.SerialNumber = "SN-SESSION-3";
            Assert.True(await intake.CommitOrUpdateEntryAsync(third));
            Assert.Equal("Synthetic Book 9", third.CommittedDevice!.Model);

            // A different part is never filled.
            var fourth = intake.DeviceEntries[3];
            fourth.PartNumber = "SYN-9XY";
            fourth.SerialNumber = "SN-SESSION-4";
            Assert.True(await intake.CommitOrUpdateEntryAsync(fourth));
            Assert.Equal(string.Empty, fourth.CommittedDevice!.Model);

            // Text typed into a saved row's Model box but not yet updated is never replaced.
            var fifth = intake.DeviceEntries[4];
            fifth.PartNumber = "SYN-7ZZ";
            fifth.SerialNumber = "SN-SESSION-5";
            Assert.True(await intake.CommitOrUpdateEntryAsync(fifth));
            fifth.ModelName = "Typed But Not Saved";
            var sixth = intake.DeviceEntries[5];
            sixth.PartNumber = "syn7zz";
            sixth.SerialNumber = "SN-SESSION-6";
            sixth.ModelName = "Other Model";
            Assert.True(await intake.CommitOrUpdateEntryAsync(sixth));
            Assert.Equal("Typed But Not Saved", fifth.ModelName);
            Assert.Equal(string.Empty, fifth.CommittedDevice!.Model);

        }
        finally
        {
            SqliteConnection.ClearAllPools();
            DeleteTemporaryFolder(folder);
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var timeout = DateTime.UtcNow.AddSeconds(10);
        while (!condition() && DateTime.UtcNow < timeout)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    private static EquipmentTransaction BuildTransaction(string id, string serial, string part, string model) => new()
    {
        Id = id,
        Customer = new CustomerIdentity { Rank = "A1C", FirstName = "Synthetic", LastName = "Tester" },
        PhoneNumber = "555-0100",
        Technician = "SSgt Tester",
        Organization = "Test Organization",
        TicketNumber = id,
        IssuedAt = DateTimeOffset.Now,
        CreatedAt = DateTimeOffset.Now,
        PdfPath = Path.Combine(Path.GetTempPath(), id + ".pdf"),
        Devices = [new DeviceRecord { PartNumber = part, Model = model, SerialNumber = serial, Status = DeviceStatusCatalog.InShop }]
    };

    private static string CreateTemporaryFolder()
    {
        var path = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteTemporaryFolder(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Cleanup must not hide the test result.
        }
    }
}
