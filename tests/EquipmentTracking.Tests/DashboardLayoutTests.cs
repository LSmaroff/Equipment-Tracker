using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EquipmentTracking.App.Infrastructure;
using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;
using EquipmentTracking.App.ViewModels;
using EquipmentTracking.App.Views;
using Microsoft.Data.Sqlite;

namespace EquipmentTracking.Tests;

public sealed class DashboardLayoutTests
{
    [Fact]
    public void DashboardSearchControlsAndIntakeSuggestionsRender()
    {
        // Shared resource-only Application over a synthetic temporary database; no operational data is used.
        var folder = Path.Combine(Path.GetTempPath(), "EquipmentTrackingTests", Guid.NewGuid().ToString("N"));
        try
        {
            WpfUiTestHost.Run(() =>
            {
                // Database setup runs off the UI thread; the view model itself is
                // created and loaded on this UI thread, as it is in the application.
                var services = Task.Run(() => CreateServicesAsync(folder)).GetAwaiter().GetResult();
                var viewModel = services();
                RunWithDispatcher(async () =>
                {
                    await viewModel.RefreshAsync();
                    viewModel.SearchQuery = "Overdue";
                    await viewModel.LiveSearchTask;
                    viewModel.SelectedTransaction = viewModel.Transactions.First();
                });
                var dashboard = new DashboardView { DataContext = viewModel };
                // 1172 = the default 1440-pixel window minus the 268-pixel navigation column.
                Render(dashboard, 1172, 1150, "dashboard-search-filters");

                var searchBox = Assert.Single(Descendants<TextBox>(dashboard), box => box.Name == "TransactionSearchBox");
                var clear = Assert.Single(Descendants<Button>(dashboard), button => button.Name == "ClearSearchButton");
                Assert.Equal(Visibility.Visible, clear.Visibility);
                var boxBounds = searchBox.TransformToAncestor(dashboard).TransformBounds(new Rect(searchBox.RenderSize));
                var clearBounds = clear.TransformToAncestor(dashboard).TransformBounds(new Rect(clear.RenderSize));
                Assert.True(boxBounds.Contains(clearBounds), "The clear button must sit inside the search box.");
                Assert.True(boxBounds.Right - clearBounds.Left <= searchBox.Padding.Right,
                    "Search text must not run underneath the clear button.");

                var grid = Assert.Single(Descendants<DataGrid>(dashboard));
                // Active view: compact ID with full ID on hover, Days shown, always-blank Closed hidden.
                Assert.Equal(Visibility.Visible, grid.Columns.Single(column => Equals(column.Header, "Days")).Visibility);
                Assert.Equal(Visibility.Collapsed, grid.Columns.Single(column => Equals(column.Header, "Closed")).Visibility);
                var idCell = Assert.Single(Descendants<TextBlock>(grid), text => text.Text == "LAYOUT01");
                Assert.Equal("TX-20260801-090000-LAYOUT01", idCell.ToolTip);
                foreach (var column in grid.Columns.Where(column => column.Visibility == Visibility.Visible))
                {
                    var required = column.Width.IsAbsolute ? column.Width.Value : column.MinWidth;
                    Assert.True(column.ActualWidth >= required - 1, $"{column.Header} column was squeezed to {column.ActualWidth}.");
                }
                Assert.Contains(Descendants<TextBlock>(dashboard), text => text.Text == "1 of 2 records");

                new ThemeService().Apply("Graphite");
                Render(dashboard, 1172, 1150, "dashboard-graphite");
                Assert.Equal("#FF121417", Application.Current.Resources["AppBackgroundBrush"].ToString());
                new ThemeService().Apply("Dark");

                // Colour legend shows day ranges only, no band names.
                var legendTexts = Descendants<TextBlock>(dashboard).Select(text => text.Text).ToArray();
                Assert.Contains("0–7 days", legendTexts);
                Assert.Contains("8–14 days", legendTexts);
                Assert.Contains("15–28 days", legendTexts);
                Assert.Contains("29+ days", legendTexts);
                Assert.DoesNotContain(legendTexts, text => text.StartsWith("New ", StringComparison.Ordinal) || text.StartsWith("Too old", StringComparison.Ordinal));

                // Next-step callout offers the existing pickup command for the selected ready record.
                Assert.Contains(Descendants<TextBlock>(dashboard), text => text.Text.Contains("ready for pickup", StringComparison.Ordinal));
                var nextStep = Assert.Single(Descendants<Button>(dashboard),
                    button => Equals(button.Content, "Start pickup (Alt+S)"));
                Assert.Equal(Visibility.Visible, nextStep.Visibility);
                Assert.Same(viewModel.PartialPickupCommand, nextStep.Command);

                // Row actions: right-click menu and the left-hand keymap (Alt+S/D/F/R/C, F5) bound to the
                // existing commands, followed by the 0.9.8-0.9.11 aliases kept for muscle memory.
                var menu = Assert.IsType<ContextMenu>(grid.ContextMenu);
                Assert.Equal(
                    new[] { "Start pickup", "Close out 1297", "Documents", "Open PDF", "Print 1297's", "Copy full 1297 ID" },
                    menu.Items.OfType<MenuItem>().Select(item => (string)item.Header));
                var gestures = dashboard.InputBindings.OfType<KeyBinding>()
                    .Select(binding => $"{binding.Modifiers}+{binding.Key}").ToArray();
                Assert.Equal(new[] { "Alt+S", "Alt+D", "Alt+F", "Alt+R", "Alt+C", "None+F5", "Alt+P", "Control+O", "Control+P" }, gestures);
                var commands = dashboard.InputBindings.OfType<KeyBinding>().Select(binding => binding.Command).ToArray();
                Assert.Equal(new System.Windows.Input.ICommand[]
                {
                    viewModel.PartialPickupCommand, viewModel.DocumentsCommand, viewModel.OpenSelectedPdfCommand,
                    viewModel.PrintTwoCopiesCommand, viewModel.CloseoutSelectedCommand, viewModel.RefreshCommand,
                    viewModel.PartialPickupCommand, viewModel.OpenSelectedPdfCommand, viewModel.PrintTwoCopiesCommand
                }, commands);

                // The distribution lives in the inspector; collapsing it hides that section and offers
                // Show distribution above the table. The queue keeps its width.
                var tableWidthWithChart = grid.ActualWidth;
                viewModel.ToggleChartCommand.Execute(null);
                Render(dashboard, 1172, 1150, "dashboard-chart-collapsed");
                var chartTitle = Descendants<TextBlock>(dashboard).Single(text => text.Text == "Device distribution");
                var chartCard = (Border)Ancestors(chartTitle).First(item => item is Border { Child: Grid } border && border.Style != null);
                Assert.Equal(Visibility.Collapsed, chartCard.Visibility);
                Assert.True(grid.ActualWidth >= tableWidthWithChart - 1, "Hiding the distribution must not shrink the table.");
                Assert.Contains(Descendants<Button>(dashboard),
                    button => button.Command == viewModel.ToggleChartCommand && button.Visibility == Visibility.Visible);
                viewModel.ToggleChartCommand.Execute(null);

                Task.Run(() => SqliteConnection.ClearAllPools()).GetAwaiter().GetResult();

                var intake = new IntakeView();
                var popup = Assert.IsType<Popup>(intake.FindName("CatalogSuggestionPopup"));
                var list = Assert.IsType<ListBox>(intake.FindName("CatalogSuggestionList"));
                var suggestions = Assert.IsAssignableFrom<FrameworkElement>(popup.Child);
                popup.Child = null;
                list.ItemsSource = new[]
                {
                    new ModelCatalogEntry { PartNumber = "A4TH1AV", ModelName = "HP EliteBook 645" },
                    new ModelCatalogEntry { PartNumber = "8A3-HP", ModelName = "HP EliteBook 830 G8" }
                };
                list.SelectedIndex = 0;
                Render(suggestions, 320, 170, "intake-catalog-suggestions");
                Assert.Equal(2, Descendants<ListBoxItem>(suggestions).Count());
            });
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            try { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
            catch { /* Cleanup must not hide the test result. */ }
        }
    }

    private static void RunWithDispatcher(Func<Task> action)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var task = action();
        task.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
        System.Windows.Threading.Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
    }

    private static async Task<Func<DashboardViewModel>> CreateServicesAsync(string folder)
    {
        SQLitePCL.Batteries_V2.Init();
        Directory.CreateDirectory(folder);
        var paths = new AppPaths(folder);
        var logger = new FileLogger(paths);
        var database = new DatabaseService(paths, logger, new BackupService(paths, logger));
        await database.InitializeAsync(createAutomaticBackup: false);
        var settings = new SettingsService(paths, logger);
        await settings.LoadAsync();
        foreach (var (id, name, days, status) in new[]
                 {
                     ("TX-20260801-090000-LAYOUT01", "Overdue", 30, DeviceStatusCatalog.ReadyForPickup),
                     ("TX-20261009-090000-LAYOUT02", "Current", 2, DeviceStatusCatalog.InShop)
                 })
        {
            var issued = (DateTimeOffset)DateTimeOffset.Now.Date.AddDays(-days).AddHours(9);
            await database.InsertTransactionAsync(new EquipmentTransaction
            {
                Id = id,
                Customer = new CustomerIdentity { Rank = "SSgt", FirstName = "Synthetic", LastName = name },
                PhoneNumber = "555-0100",
                Technician = "SSgt Technician",
                Organization = "58 SOW",
                TicketNumber = $"SYN-{name.ToUpperInvariant()}",
                IssuedAt = issued,
                CreatedAt = issued,
                PdfPath = Path.Combine(folder, $"{id}.pdf"),
                Devices =
                [
                    new DeviceRecord
                    {
                        PartNumber = "SYN-PART", Model = "Synthetic Model",
                        SerialNumber = $"SN-{id}", Status = status
                    }
                ]
            });
        }

        var printJobs = new PrintJobService(paths, logger);
        return () => new DashboardViewModel(
            database,
            new TransactionWorkflowService(
                paths, settings, new PdfFormService(logger),
                new SignatureExtractionService(new CertificateNameParser(), logger), database,
                new ExcelExportService(database, settings, logger), new FileNameService(),
                new WorkflowJournalService(paths, logger), logger),
            new AdobeService(settings, logger),
            printJobs,
            new RecordCodeService(),
            new StatusService(),
            logger,
            new TransactionDocumentService(database, settings, printJobs),
            settings)
        {
            LiveSearchDelay = TimeSpan.FromMilliseconds(1)
        };
    }

    private static void Render(FrameworkElement content, int width, int height, string name)
    {
        if (content.Parent is Border previousHost)
        {
            previousHost.Child = null;
        }

        var host = new Border { Background = (Brush)Application.Current.Resources["AppBackgroundBrush"], Child = content };
        host.Measure(new Size(width, height));
        host.Arrange(new Rect(0, 0, width, height));
        host.UpdateLayout();
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { },
            System.Windows.Threading.DispatcherPriority.ContextIdle);
        host.UpdateLayout();

        var output = Environment.GetEnvironmentVariable("ETP_UI_QA_OUTPUT");
        if (string.IsNullOrWhiteSpace(output)) return;
        Directory.CreateDirectory(output);
        var image = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        image.Render(host);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var file = File.Create(Path.Combine(output, name + ".png"));
        encoder.Save(file);
    }

    private static IEnumerable<DependencyObject> Ancestors(DependencyObject item)
    {
        for (var parent = VisualTreeHelper.GetParent(item); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            yield return parent;
        }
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
