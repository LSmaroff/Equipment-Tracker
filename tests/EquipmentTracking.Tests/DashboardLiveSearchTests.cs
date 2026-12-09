using EquipmentTracking.App.Infrastructure;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.ViewModels;
using Microsoft.Data.Sqlite;

namespace EquipmentTracking.Tests;

public sealed class DashboardLiveSearchTests
{
    private const string OldReadyId = "TX-20260801-090000-AAAA0001";
    private const string RecentInShopId = "TX-20261009-090000-BBBB0002";
    private const string MidReadyId = "TX-20260920-090000-CCCC0003";

    [Fact]
    public async Task SearchTransactions_FiltersReadyAndAgeAndReportsDaysOpen()
    {
        using var fixture = await Fixture.CreateAsync();
        var database = fixture.Database;

        var all = await database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.All);
        Assert.Equal(3, all.Count);
        var old = Assert.Single(all, item => item.TransactionId == OldReadyId);
        Assert.Equal(40, old.DaysOpen);
        Assert.Equal(ShopAgeBand.TooOld, old.AgeBand);
        Assert.Equal(1, old.ReadyForPickupCount);
        var recent = Assert.Single(all, item => item.TransactionId == RecentInShopId);
        Assert.Equal(2, recent.DaysOpen);
        Assert.Equal(ShopAgeBand.New, recent.AgeBand);
        Assert.Equal(0, recent.ReadyForPickupCount);
        Assert.Equal(ShopAgeBand.Old, Assert.Single(all, item => item.TransactionId == MidReadyId).AgeBand);

        var ready = await database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.ReadyForPickup);
        Assert.Equal(new[] { MidReadyId, OldReadyId }.Order(), ready.Select(item => item.TransactionId).Order());

        // Age filters list the oldest first: Old covers 15+ days, Too old 29+ days.
        var oldAndOlder = await database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.Old);
        Assert.Equal(new[] { OldReadyId, MidReadyId }, oldAndOlder.Select(item => item.TransactionId));
        var tooOld = await database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.TooOld);
        Assert.Equal(OldReadyId, Assert.Single(tooOld).TransactionId);

        // Filters combine with search text.
        var readyAndText = await database.SearchTransactionsAsync("Middle", archivedOnly: false, DashboardRecordFilter.ReadyForPickup);
        Assert.Equal(MidReadyId, Assert.Single(readyAndText).TransactionId);
    }

    [Fact]
    public async Task DaysOpen_UsesLocalDateEvenWhenIssuedAtIsStoredInUtc()
    {
        // Signature times are stored with a +00:00 offset. Pick a local time whose UTC
        // date differs from the local date (late evening west of UTC, early morning east).
        using var fixture = await Fixture.CreateAsync();
        var offset = DateTimeOffset.Now.Offset;
        var localTime = offset < TimeSpan.Zero ? new TimeSpan(23, 30, 0) : new TimeSpan(0, 30, 0);
        var issuedLocal = new DateTimeOffset(DateTime.Today.AddDays(-15).Add(localTime), offset);
        var transaction = Fixture.BuildTransactionForTest("TX-20260101-000000-UTCSIGN1", "Utcsigned", "TICKET-UTC",
            issuedLocal.ToUniversalTime(), DeviceStatusCatalog.InShop);
        Assert.True(await fixture.Database.InsertTransactionAsync(transaction));

        var row = Assert.Single(await fixture.Database.SearchTransactionsAsync(
            "Utcsigned", archivedOnly: false, DashboardRecordFilter.All));
        Assert.Equal(15, row.DaysOpen);
        Assert.Equal(ShopAgeBand.Old, row.AgeBand);
        Assert.Contains(await fixture.Database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.Old),
            item => item.TransactionId == transaction.Id);
    }

    [Fact]
    public async Task ResultCount_ShowsTotalWhenTheLoadLimitHidesRecords()
    {
        using var fixture = await Fixture.CreateAsync();
        for (var index = 0; index < 250; index++)
        {
            Assert.True(await fixture.Database.InsertTransactionAsync(Fixture.BuildTransactionForTest(
                $"TX-20261001-000000-BULK{index:D4}", $"Bulk{index}", $"BULK-{index}",
                DateTimeOffset.Now.AddDays(-1), DeviceStatusCatalog.InShop)));
        }

        var viewModel = fixture.CreateViewModel();
        await viewModel.RefreshAsync();
        Assert.Equal(250, viewModel.Transactions.Count);
        Assert.Equal("250 of 253 records", viewModel.ResultCountText);
    }

    [Theory]
    [InlineData(0, ShopAgeBand.New)]
    [InlineData(7, ShopAgeBand.New)]
    [InlineData(8, ShopAgeBand.Average)]
    [InlineData(14, ShopAgeBand.Average)]
    [InlineData(15, ShopAgeBand.Old)]
    [InlineData(28, ShopAgeBand.Old)]
    [InlineData(29, ShopAgeBand.TooOld)]
    [InlineData(400, ShopAgeBand.TooOld)]
    public void ShopAge_BandBoundaries(int days, ShopAgeBand expected)
    {
        Assert.Equal(expected, ShopAge.FromDays(days));
    }

    [Fact]
    public void ShopAge_DescriptionsAreDayRangesOnly()
    {
        Assert.Equal(
            new[] { "0–7 days", "8–14 days", "15–28 days", "29+ days" },
            new[] { ShopAgeBand.New, ShopAgeBand.Average, ShopAgeBand.Old, ShopAgeBand.TooOld }.Select(ShopAge.Describe));
        Assert.Equal("12 day(s) in the shop (colour for 8–14 days)",
            new RecentTransactionItem { TransactionId = "TX-1", DaysOpen = 12, AgeBand = ShopAgeBand.Average }.AgeDescription);
    }

    [Fact]
    public async Task SearchTransactions_ArchivedRowsHaveNoDaysOpenOrAgeBand()
    {
        using var fixture = await Fixture.CreateAsync();
        await fixture.Database.ArchiveTransactionAsync(
            OldReadyId,
            Path.Combine(fixture.Folder, "archive", "old.pdf"),
            "TSgt Closer",
            DateTimeOffset.Now);

        var archived = Assert.Single(await fixture.Database.SearchTransactionsAsync(
            string.Empty, archivedOnly: true, DashboardRecordFilter.All));
        Assert.Null(archived.DaysOpen);
        Assert.Equal(ShopAgeBand.None, archived.AgeBand);
        Assert.Equal("Archived", archived.AgeDescription);
        Assert.Empty(await fixture.Database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.TooOld));
    }

    [Fact]
    public async Task TypingUpdatesResultsAfterPauseAndClearRestoresFullList()
    {
        using var fixture = await Fixture.CreateAsync();
        var viewModel = fixture.CreateViewModel();
        await viewModel.RefreshAsync();
        Assert.Equal(3, viewModel.Transactions.Count);
        Assert.Equal("3 records", viewModel.ResultCountText);

        // Only the final text is applied; earlier keystrokes are superseded.
        viewModel.SearchQuery = "Ol";
        viewModel.SearchQuery = "Oldest";
        await viewModel.LiveSearchTask;
        Assert.Equal(OldReadyId, Assert.Single(viewModel.Transactions).TransactionId);
        Assert.Equal("1 of 3 records", viewModel.ResultCountText);
        Assert.True(viewModel.ClearSearchCommand.CanExecute(null));

        // Deleting text also refreshes.
        viewModel.SearchQuery = "Ticket";
        await viewModel.LiveSearchTask;
        Assert.Equal(3, viewModel.Transactions.Count);

        viewModel.SearchQuery = "Recent";
        await viewModel.LiveSearchTask;
        Assert.Single(viewModel.Transactions);

        viewModel.ClearSearchCommand.Execute(null);
        await viewModel.LiveSearchTask;
        Assert.Equal(string.Empty, viewModel.SearchQuery);
        Assert.False(viewModel.HasSearchQuery);
        Assert.False(viewModel.ClearSearchCommand.CanExecute(null));
        Assert.Equal(3, viewModel.Transactions.Count);
        Assert.Equal("3 records", viewModel.ResultCountText);
    }

    [Fact]
    public async Task QuickFiltersApplyImmediatelyAndAreIgnoredInArchive()
    {
        using var fixture = await Fixture.CreateAsync();
        var viewModel = fixture.CreateViewModel();
        await viewModel.RefreshAsync();

        viewModel.SelectedQuickFilter = DashboardViewModel.ReadyForPickupFilter;
        await viewModel.LiveSearchTask;
        Assert.Equal(2, viewModel.Transactions.Count);
        Assert.Equal("2 of 3 records", viewModel.ResultCountText);

        viewModel.SelectedQuickFilter = DashboardViewModel.OldFilter;
        await viewModel.LiveSearchTask;
        Assert.Equal(new[] { OldReadyId, MidReadyId }, viewModel.Transactions.Select(item => item.TransactionId));

        viewModel.SelectedTransactionScope = "Archive";
        await viewModel.LiveSearchTask;
        Assert.False(viewModel.IsQuickFilterEnabled);
        Assert.Empty(viewModel.Transactions);
    }

    [Fact]
    public async Task ScannedRecordCodeIsResolvedByExactSearchAndResetsQuickFilter()
    {
        using var fixture = await Fixture.CreateAsync();
        var viewModel = fixture.CreateViewModel();
        await viewModel.RefreshAsync();
        viewModel.SelectedQuickFilter = DashboardViewModel.TooOldFilter;
        await viewModel.LiveSearchTask;

        // A complete QR payload does not start a live search of its own.
        var liveSearchBeforeScan = viewModel.LiveSearchTask;
        viewModel.SearchQuery = new RecordCodeService().BuildPayload(RecentInShopId);
        Assert.Same(liveSearchBeforeScan, viewModel.LiveSearchTask);

        await viewModel.SearchAsync();
        Assert.Equal(DashboardViewModel.AllRecordsFilter, viewModel.SelectedQuickFilter);
        Assert.Equal(RecentInShopId, Assert.Single(viewModel.Transactions).TransactionId);
        Assert.Equal(RecentInShopId, viewModel.SelectedTransaction?.TransactionId);
    }

    [Fact]
    public async Task NextStepSuggestsPickupDocumentsOrNothing()
    {
        using var fixture = await Fixture.CreateAsync();
        var viewModel = fixture.CreateViewModel();
        await viewModel.RefreshAsync();
        Assert.False(viewModel.HasNextStep);

        viewModel.SelectedTransaction = viewModel.Transactions.Single(item => item.TransactionId == OldReadyId);
        Assert.True(viewModel.HasNextStep);
        Assert.Same(viewModel.PartialPickupCommand, viewModel.NextStepCommand);
        Assert.Equal("Start pickup (Alt+S)", viewModel.NextStepActionLabel);
        Assert.Contains("all 1 remaining device(s) are ready", viewModel.NextStepMessage);

        viewModel.SelectedTransaction = viewModel.Transactions.Single(item => item.TransactionId == RecentInShopId);
        Assert.True(viewModel.HasNextStep);
        Assert.False(viewModel.HasNextStepAction);
        Assert.Contains("no devices are ready", viewModel.NextStepMessage);

        await fixture.Database.ArchiveTransactionAsync(
            MidReadyId, Path.Combine(fixture.Folder, "archive", "mid.pdf"), "TSgt Closer", DateTimeOffset.Now);
        viewModel.SelectedTransactionScope = "Archive";
        await viewModel.LiveSearchTask;
        viewModel.SelectedTransaction = Assert.Single(viewModel.Transactions);
        Assert.Same(viewModel.DocumentsCommand, viewModel.NextStepCommand);
        Assert.Equal("Documents (Alt+D)", viewModel.NextStepActionLabel);
    }

    [Fact]
    public async Task ChartCollapseIsRememberedForTheWorkstation()
    {
        using var fixture = await Fixture.CreateAsync();
        var viewModel = fixture.CreateViewModel();
        Assert.False(viewModel.IsChartCollapsed);

        viewModel.ToggleChartCommand.Execute(null);
        Assert.True(viewModel.IsChartCollapsed);
        Assert.False(viewModel.IsChartVisible);
        await WaitUntilAsync(() => fixture.Settings.Current.DashboardChartCollapsed);

        var reloaded = new SettingsService(fixture.Paths, fixture.Logger);
        await reloaded.LoadAsync();
        Assert.True(reloaded.Current.DashboardChartCollapsed);
        Assert.True(fixture.CreateViewModel().IsChartCollapsed);

        // Settings.Current changes just before the save returns; the command
        // ignores a second click until its first run has finished.
        await WaitUntilAsync(() => viewModel.ToggleChartCommand.CanExecute(null));
        viewModel.ToggleChartCommand.Execute(null);
        await WaitUntilAsync(() => !fixture.Settings.Current.DashboardChartCollapsed);
        Assert.False(viewModel.IsChartCollapsed);
    }

    [Fact]
    public async Task SavedSearchesPersistApplyAndRemove()
    {
        using var fixture = await Fixture.CreateAsync();
        var viewModel = fixture.CreateViewModel();
        await viewModel.RefreshAsync();

        Assert.False(viewModel.SaveSearchCommand.CanExecute(null));
        viewModel.SearchQuery = "  Middle  ";
        Assert.True(viewModel.SaveSearchCommand.CanExecute(null));
        viewModel.SaveSearchCommand.Execute(null);
        await WaitUntilAsync(() => viewModel.SavedSearches.Count == 1);
        Assert.Equal(new[] { "Middle" }, viewModel.SavedSearches);
        Assert.Equal("Middle", viewModel.SelectedSavedSearch);
        Assert.False(viewModel.SaveSearchCommand.CanExecute(null));

        var reloaded = new SettingsService(fixture.Paths, fixture.Logger);
        await reloaded.LoadAsync();
        Assert.Equal(new[] { "Middle" }, reloaded.Current.SavedDashboardSearches);

        viewModel.ClearSearchCommand.Execute(null);
        await viewModel.LiveSearchTask;
        Assert.Null(viewModel.SelectedSavedSearch);

        viewModel.SelectedSavedSearch = "Middle";
        await viewModel.LiveSearchTask;
        Assert.Equal("Middle", viewModel.SearchQuery);
        Assert.Equal(MidReadyId, Assert.Single(viewModel.Transactions).TransactionId);

        viewModel.RemoveSavedSearchCommand.Execute(null);
        await WaitUntilAsync(() => viewModel.SavedSearches.Count == 0);
        Assert.Empty(viewModel.SavedSearches);
        Assert.Null(viewModel.SelectedSavedSearch);
        await reloaded.LoadAsync();
        Assert.Empty(reloaded.Current.SavedDashboardSearches);
    }

    // Command Execute is fire-and-forget; wait for its observable effect.
    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var timeout = DateTime.UtcNow.AddSeconds(10);
        while (!condition() && DateTime.UtcNow < timeout)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    private sealed class Fixture : IDisposable
    {
        private Fixture(string folder, AppPaths paths, FileLogger logger, DatabaseService database, SettingsService settings)
        {
            Folder = folder;
            Paths = paths;
            Logger = logger;
            Database = database;
            Settings = settings;
        }

        public string Folder { get; }
        public AppPaths Paths { get; }
        public FileLogger Logger { get; }
        public DatabaseService Database { get; }
        public SettingsService Settings { get; }
        private WorkflowJournalService? Journals { get; set; }

        public static async Task<Fixture> CreateAsync()
        {
            SQLitePCL.Batteries_V2.Init();
            var folder = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            var paths = new AppPaths(folder);
            var logger = new FileLogger(paths);
            var database = new DatabaseService(paths, logger, new BackupService(paths, logger));
            await database.InitializeAsync(createAutomaticBackup: false);
            var settings = new SettingsService(paths, logger);
            await settings.LoadAsync();

            var today = DateTimeOffset.Now.Date;
            Assert.True(await database.InsertTransactionAsync(BuildTransaction(
                OldReadyId, "Oldest", "TICKET-OLD", today.AddDays(-40).AddHours(9), DeviceStatusCatalog.ReadyForPickup)));
            Assert.True(await database.InsertTransactionAsync(BuildTransaction(
                RecentInShopId, "Recent", "TICKET-RECENT", today.AddDays(-2).AddHours(9), DeviceStatusCatalog.InShop)));
            Assert.True(await database.InsertTransactionAsync(BuildTransaction(
                MidReadyId, "Middle", "TICKET-MID", today.AddDays(-21).AddHours(9), DeviceStatusCatalog.ReadyForPickup)));

            return new Fixture(folder, paths, logger, database, settings);
        }

        public DashboardViewModel CreateViewModel()
        {
            var pdf = new PdfFormService(Logger);
            var signature = new SignatureExtractionService(new CertificateNameParser(), Logger);
            var excel = new ExcelExportService(Database, Settings, Logger);
            Journals = new WorkflowJournalService(Paths, Logger);
            var workflow = new TransactionWorkflowService(
                Paths, Settings, pdf, signature, Database, excel, new FileNameService(), Journals, Logger);
            return new DashboardViewModel(
                Database,
                workflow,
                new AdobeService(Settings, Logger),
                new PrintJobService(Paths, Logger),
                new RecordCodeService(),
                new StatusService(),
                Logger,
                new TransactionDocumentService(Database, Settings, new PrintJobService(Paths, Logger)),
                Settings)
            {
                LiveSearchDelay = TimeSpan.FromMilliseconds(20)
            };
        }

        public void Dispose()
        {
            Journals?.Dispose();
            SqliteConnection.ClearAllPools();
            try
            {
                if (Directory.Exists(Folder))
                {
                    Directory.Delete(Folder, recursive: true);
                }
            }
            catch
            {
                // Cleanup must not hide the test result.
            }
        }

        public static EquipmentTransaction BuildTransactionForTest(
            string id, string lastName, string ticket, DateTimeOffset issuedAt, string status) =>
            BuildTransaction(id, lastName, ticket, issuedAt, status);

        private static EquipmentTransaction BuildTransaction(
            string id,
            string lastName,
            string ticket,
            DateTimeOffset issuedAt,
            string status) => new()
        {
            Id = id,
            Customer = new CustomerIdentity
            {
                Rank = "SSgt",
                FirstName = "Test",
                LastName = lastName,
                OriginalName = $"{lastName.ToUpperInvariant()}.TEST"
            },
            PhoneNumber = "555-0100",
            Technician = "SSgt Technician",
            Organization = "58 SOW",
            TicketNumber = ticket,
            IssuedAt = issuedAt,
            CreatedAt = issuedAt,
            PdfPath = Path.Combine(Path.GetTempPath(), $"{id}.pdf"),
            PdfSignerName = "Signer, Test",
            Devices =
            [
                new DeviceRecord
                {
                    PartNumber = $"PART-{lastName}",
                    Model = $"Model {lastName}",
                    SerialNumber = $"SN-{id}",
                    AssetTag = string.Empty,
                    Status = status
                }
            ]
        };
    }
}
