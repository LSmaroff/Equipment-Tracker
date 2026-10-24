using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EquipmentTracking.App.Infrastructure;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.ViewModels;
using EquipmentTracking.App.Views;
using Microsoft.Data.Sqlite;

namespace EquipmentTracking.Tests;

// End-to-end scenario over 50 synthetic 1297s: every query, filter, age band,
// next-step suggestion, search path, and model lookup is checked against values
// computed independently from the seed data. No operational data is used.
public sealed class FiftyRecordScenarioTests
{
    private const int RecordCount = 50;
    private const int ArchivedCount = 8;

    private static readonly (string Part, string Model)[] Parts =
    [
        ("A4TH1AV", "HP EliteBook 645"),
        ("8A3-HP", "HP EliteBook 830 G8"),
        ("DELL-7420", "Dell Latitude 7420"),
        ("XHP-DOCK", "Thunderbolt Dock"),
        ("20U9S0X100", "ThinkPad X13")
    ];

    private sealed record Seed(
        string Id, string Ticket, string LastName, int DaysOpen, bool Archived,
        List<(string Serial, string Part, string Model, string Status)> Devices);

    [Fact]
    public async Task FiftyRecords_QueriesFiltersChipsSearchAndLearningAgree()
    {
        SQLitePCL.Batteries_V2.Init();
        var folder = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var paths = new AppPaths(folder);
            var logger = new FileLogger(paths);
            var database = new DatabaseService(paths, logger, new BackupService(paths, logger));
            await database.InitializeAsync(createAutomaticBackup: false);
            var settings = new SettingsService(paths, logger);
            await settings.LoadAsync();
            var seeds = BuildSeeds();

            foreach (var seed in seeds)
            {
                Assert.True(await database.InsertTransactionAsync(ToTransaction(seed, folder)));
            }

            foreach (var seed in seeds.Where(seed => seed.Archived))
            {
                await database.ArchiveTransactionAsync(
                    seed.Id, Path.Combine(folder, "archive", seed.Id + ".pdf"), "TSgt Closer", DateTimeOffset.Now);
            }

            var active = seeds.Where(seed => !seed.Archived).ToArray();

            // Summary tiles.
            var summary = await database.GetDashboardSummaryAsync();
            Assert.Equal(RecordCount - ArchivedCount, summary.ActiveTransactionCount);
            Assert.Equal(ArchivedCount, summary.ArchivedTransactionCount);
            Assert.Equal(active.Sum(seed => seed.Devices.Count(d => d.Status != DeviceStatusCatalog.Returned)), summary.ActiveDeviceCount);
            var returnedToday = seeds.Sum(seed => seed.Devices.Count(d => d.Status == DeviceStatusCatalog.Returned && seed.DaysOpen == 0))
                + seeds.Where(seed => seed.Archived).Sum(seed => seed.Devices.Count(d => d.Status != DeviceStatusCatalog.Returned));
            Assert.Equal(returnedToday, summary.ReturnedTodayCount);

            // Every active row: days open, age band, counts.
            var stopwatch = Stopwatch.StartNew();
            var rows = await database.SearchTransactionsAsync(string.Empty, archivedOnly: false, DashboardRecordFilter.All);
            stopwatch.Stop();
            Assert.True(stopwatch.ElapsedMilliseconds < 2000, $"Full active search took {stopwatch.ElapsedMilliseconds} ms.");
            Assert.Equal(active.Length, rows.Count);
            foreach (var seed in active)
            {
                var row = Assert.Single(rows, item => item.TransactionId == seed.Id);
                Assert.Equal(seed.DaysOpen, row.DaysOpen);
                Assert.Equal(ShopAge.FromDays(seed.DaysOpen), row.AgeBand);
                Assert.Equal(seed.Devices.Count, row.DeviceCount);
                Assert.Equal(seed.Devices.Count(d => d.Status == DeviceStatusCatalog.ReadyForPickup), row.ReadyForPickupCount);
                Assert.Equal(seed.Devices.Count(d => d.Status != DeviceStatusCatalog.Returned), row.OutstandingDeviceCount);
                Assert.Contains($"{seed.DaysOpen} day(s)", row.AgeDescription);
                var outstandingStatuses = seed.Devices
                    .Where(d => d.Status != DeviceStatusCatalog.Returned)
                    .Select(d => d.Status)
                    .Distinct()
                    .Order();
                Assert.Equal(outstandingStatuses, row.StatusSummary.Split(", ").Order());
            }

            // Every band is represented, including both sides of each boundary.
            foreach (var band in new[] { ShopAgeBand.New, ShopAgeBand.Average, ShopAgeBand.Old, ShopAgeBand.TooOld })
            {
                Assert.Contains(rows, row => row.AgeBand == band);
            }

            // Filters match independently computed sets; age filters are oldest first.
            await AssertFilter(database, DashboardRecordFilter.ReadyForPickup,
                active.Where(seed => seed.Devices.Any(d => d.Status == DeviceStatusCatalog.ReadyForPickup)), ordered: false);
            await AssertFilter(database, DashboardRecordFilter.Old, active.Where(seed => seed.DaysOpen >= ShopAge.OldMinDays), ordered: true);
            await AssertFilter(database, DashboardRecordFilter.TooOld, active.Where(seed => seed.DaysOpen >= ShopAge.TooOldMinDays), ordered: true);

            // Archived rows carry no age; age filters never return them.
            var archivedRows = await database.SearchTransactionsAsync(string.Empty, archivedOnly: true, DashboardRecordFilter.All);
            Assert.Equal(ArchivedCount, archivedRows.Count);
            Assert.All(archivedRows, row => Assert.Equal(ShopAgeBand.None, row.AgeBand));
            Assert.All(archivedRows, row => Assert.Contains(DeviceStatusCatalog.Returned, row.StatusSummary));

            // Short IDs are unique; full IDs, short IDs, tickets, and serials all find their record.
            Assert.Equal(rows.Count, rows.Select(row => row.ShortTransactionId).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            foreach (var seed in seeds)
            {
                Assert.Equal(seed.Id, Assert.Single(await database.SearchTransactionsAsync(seed.Id, seed.Archived)).TransactionId);
                Assert.Contains(await database.SearchTransactionsAsync(seed.Id[^8..], seed.Archived), row => row.TransactionId == seed.Id);
                Assert.Equal(seed.Id, Assert.Single(await database.SearchTransactionsAsync(seed.Ticket, seed.Archived)).TransactionId);
                foreach (var device in seed.Devices)
                {
                    Assert.Equal(seed.Id, Assert.Single(await database.SearchTransactionsAsync(device.Serial, seed.Archived)).TransactionId);
                }
            }

            // Model learning: every recorded part variant resolves to its model from saved devices.
            foreach (var (part, model) in Parts)
            {
                foreach (var variant in new[] { part, part.ToLowerInvariant(), part.Replace("-", " "), part + "#ABA" })
                {
                    Assert.Equal(model, await database.ResolveModelNameAsync(variant));
                }
            }

            // View model over the same data: next-step per row and exact QR lookups.
            using var journals = new WorkflowJournalService(paths, logger);
            var printJobs = new PrintJobService(paths, logger);
            var viewModel = new DashboardViewModel(database,
                new TransactionWorkflowService(paths, settings, new PdfFormService(logger),
                    new SignatureExtractionService(new CertificateNameParser(), logger), database,
                    new ExcelExportService(database, settings, logger), new FileNameService(), journals, logger),
                new AdobeService(settings, logger), printJobs, new RecordCodeService(), new StatusService(), logger,
                new TransactionDocumentService(database, settings, printJobs), settings)
            {
                LiveSearchDelay = TimeSpan.FromMilliseconds(5)
            };
            await viewModel.RefreshAsync();
            Assert.Equal($"{active.Length} records", viewModel.ResultCountText);
            foreach (var row in viewModel.Transactions.ToArray())
            {
                viewModel.SelectedTransaction = row;
                Assert.True(viewModel.HasNextStep);
                if (row.ReadyForPickupCount > 0)
                {
                    Assert.Same(viewModel.PartialPickupCommand, viewModel.NextStepCommand);
                }
                else
                {
                    Assert.False(viewModel.HasNextStepAction);
                }
            }

            var codes = new RecordCodeService();
            foreach (var seed in seeds.Where((_, index) => index % 5 == 0))
            {
                viewModel.SearchQuery = codes.BuildPayload(seed.Id);
                await viewModel.SearchAsync();
                Assert.Equal(seed.Id, viewModel.SelectedTransaction?.TransactionId);
                Assert.Equal(seed.Archived, viewModel.IsArchiveView);
            }

            viewModel.SelectedTransactionScope = "Active 1297s";
            viewModel.SearchQuery = string.Empty;
            await viewModel.LiveSearchTask;
            viewModel.SelectedQuickFilter = DashboardViewModel.TooOldFilter;
            await viewModel.LiveSearchTask;
            Assert.Equal($"{active.Count(seed => seed.DaysOpen >= ShopAge.TooOldMinDays)} of {active.Length} records", viewModel.ResultCountText);

            // Rendered: every chip on screen uses the brush for its row's band.
            WpfUiTestHost.Run(() => RenderAndCheckChips(database, settings, paths, logger));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            try { Directory.Delete(folder, recursive: true); } catch { /* Cleanup must not hide the result. */ }
        }
    }

    private static void RenderAndCheckChips(DatabaseService database, SettingsService settings, AppPaths paths, FileLogger logger)
    {
        var printJobs = new PrintJobService(paths, logger);
        var viewModel = new DashboardViewModel(database,
            new TransactionWorkflowService(paths, settings, new PdfFormService(logger),
                new SignatureExtractionService(new CertificateNameParser(), logger), database,
                new ExcelExportService(database, settings, logger), new FileNameService(),
                new WorkflowJournalService(paths, logger), logger),
            new AdobeService(settings, logger), printJobs, new RecordCodeService(), new StatusService(), logger,
            new TransactionDocumentService(database, settings, printJobs), settings);
        var frame = new System.Windows.Threading.DispatcherFrame();
        var load = viewModel.RefreshAsync();
        load.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        load.GetAwaiter().GetResult();

        var view = new DashboardView { DataContext = viewModel };
        // Host the view in a real (off-screen, never activated) window so it gets the
        // same Loaded events and layout passes as the application.
        var host = new Border { Background = (Brush)Application.Current.Resources["AppBackgroundBrush"], Child = view };
        var window = new Window
        {
            Content = host,
            Width = 1172,
            Height = 1400,
            Left = -30000,
            Top = -30000,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false
        };
        window.Show();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { },
            System.Windows.Threading.DispatcherPriority.ContextIdle);
        host.UpdateLayout();

        var expected = new Dictionary<ShopAgeBand, string>
        {
            [ShopAgeBand.New] = "SuccessSurfaceBrush",
            [ShopAgeBand.Average] = "InfoSurfaceBrush",
            [ShopAgeBand.Old] = "WarningSurfaceBrush",
            [ShopAgeBand.TooOld] = "DangerSurfaceBrush"
        };
        var checkedChips = 0;
        foreach (var row in Descendants<DataGridRow>(view))
        {
            var item = (RecentTransactionItem)row.Item;
            var chip = Descendants<Border>(row).First(border => border.Name == "Chip");
            var brush = (SolidColorBrush)chip.Background;
            Assert.Equal(((SolidColorBrush)Application.Current.Resources[expected[item.AgeBand]]).Color, brush.Color);
            checkedChips++;
        }
        Assert.True(checkedChips >= 20, $"Only {checkedChips} rows were realized for chip checks.");

        // With many rows the stretchy Customer column must still absorb the spare width
        // (no blank strip at the right edge of the table). The queue scrolls inside its own
        // pane, so the visible vertical scroll bar is not spare width.
        var grid = Descendants<DataGrid>(view).Single();
        var usedWidth = grid.Columns.Where(column => column.Visibility == Visibility.Visible).Sum(column => column.ActualWidth);
        var verticalScrollBarWidth = Descendants<System.Windows.Controls.Primitives.ScrollBar>(grid)
            .Where(bar => bar.Orientation == Orientation.Vertical && bar.Visibility == Visibility.Visible)
            .Sum(bar => bar.ActualWidth);
        Assert.True(grid.ActualWidth - verticalScrollBarWidth - usedWidth < 8, $"Table left {grid.ActualWidth - usedWidth:F0}px unused. grid={grid.ActualWidth:F0} cols=" + string.Join(",", grid.Columns.Select(c => $"{c.Header}:{c.ActualWidth:F0}/{c.Width}")) + $" rowHeader={grid.RowHeaderActualWidth:F0}");

        var output = Environment.GetEnvironmentVariable("ETP_UI_QA_OUTPUT");
        if (!string.IsNullOrWhiteSpace(output))
        {
            Directory.CreateDirectory(output);
            var image = new RenderTargetBitmap(1172, 1400, 96, 96, PixelFormats.Pbgra32);
            image.Render(host);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var file = File.Create(Path.Combine(output, "dashboard-fifty-records.png"));
            encoder.Save(file);
        }

        window.Close();
    }

    private static async Task AssertFilter(DatabaseService database, DashboardRecordFilter filter, IEnumerable<Seed> expected, bool ordered)
    {
        var expectedSeeds = expected.ToArray();
        var actual = await database.SearchTransactionsAsync(string.Empty, archivedOnly: false, filter);
        Assert.Equal(expectedSeeds.Select(seed => seed.Id).Order(), actual.Select(row => row.TransactionId).Order());
        if (ordered)
        {
            var days = actual.Select(row => row.DaysOpen!.Value).ToArray();
            Assert.Equal(days.OrderByDescending(day => day), days);
        }
    }

    private static List<Seed> BuildSeeds()
    {
        var random = new Random(1297);
        var boundaryDays = new[] { 0, 7, 8, 14, 15, 28, 29, 60 };
        var lastNames = new[] { "Sample", "Example", "Synthetic", "Demo", "Placeholder", "Testcase", "Mockdata", "Fixture" };
        var statuses = new[] { DeviceStatusCatalog.InShop, DeviceStatusCatalog.ReImaging, DeviceStatusCatalog.Troubleshooting, DeviceStatusCatalog.ReadyForPickup };
        var seeds = new List<Seed>();
        for (var index = 0; index < RecordCount; index++)
        {
            var days = index < boundaryDays.Length ? boundaryDays[index] : random.Next(0, 61);
            var devices = new List<(string, string, string, string)>();
            var deviceCount = random.Next(1, 5);
            for (var d = 0; d < deviceCount; d++)
            {
                var (part, model) = Parts[random.Next(Parts.Length)];
                // Saved part numbers are written inconsistently on purpose.
                var written = (index + d) % 3 == 0 ? part.ToLowerInvariant() : part;
                var status = d > 0 && random.Next(4) == 0 ? DeviceStatusCatalog.Returned : statuses[random.Next(statuses.Length)];
                devices.Add(($"SYN{index:D3}{d}{random.Next(1000, 9999)}", written, model, status));
            }

            // Archived records are spread across the list; keep at least one device outstanding first.
            var archived = index % 6 == 5 && seeds.Count(seed => seed.Archived) < ArchivedCount;
            seeds.Add(new Seed(
                $"TX-{DateTime.Today.AddDays(-days):yyyyMMdd}-{9 + index % 8:D2}0000-{index * 2654435761u % 0xFFFFFFFF:X8}",
                $"INC{90000 + index}",
                $"{lastNames[index % lastNames.Length]}{index:D2}",
                days,
                archived,
                devices));
        }

        Assert.Equal(ArchivedCount, seeds.Count(seed => seed.Archived));
        return seeds;
    }

    private static EquipmentTransaction ToTransaction(Seed seed, string folder)
    {
        var issued = (DateTimeOffset)DateTime.Today.AddDays(-seed.DaysOpen).AddHours(9);
        return new EquipmentTransaction
        {
            Id = seed.Id,
            Customer = new CustomerIdentity { Rank = "SSgt", FirstName = "Synthetic", LastName = seed.LastName },
            PhoneNumber = "555-0100",
            Technician = "SSgt Technician",
            Organization = "58 SOW",
            TicketNumber = seed.Ticket,
            IssuedAt = issued,
            CreatedAt = issued,
            PdfPath = Path.Combine(folder, seed.Id + ".pdf"),
            Devices = seed.Devices.Select(device => new DeviceRecord
            {
                PartNumber = device.Part,
                Model = device.Model,
                SerialNumber = device.Serial,
                Status = device.Status,
                ReturnedAt = device.Status == DeviceStatusCatalog.Returned ? issued : null
            }).ToList()
        };
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) yield return match;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }
}
