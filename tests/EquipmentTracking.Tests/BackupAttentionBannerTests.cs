using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EquipmentTracking.App;

namespace EquipmentTracking.Tests;

public sealed class BackupAttentionBannerTests
{
    [Fact]
    public void BackupWarningIsVisibleInsideTheWindowOnlyWhileBackupsFail()
    {
        WpfUiTestHost.Run(() =>
        {
            var shell = new ShellStub
            {
                HasBackupAttention = true,
                BackupAttentionMessage =
                    "Scheduled backup is failing. Last successful backup: 8/11/2026 3:36 AM. Reason: An official 1297 record " +
                    "referenced by the database is missing. The scheduled backup was stopped so it cannot be treated as complete. " +
                    "See Settings > Backups."
            };
            var window = new MainWindow
            {
                DataContext = shell,
                Width = 1180,
                Height = 700,
                Left = -20000,
                Top = -20000,
                ShowActivated = false,
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.Manual
            };
            try
            {
                window.Show();
                window.UpdateLayout();

                var text = (TextBlock)window.FindName("BackupAttentionText");
                Assert.True(text.IsVisible);
                Assert.True(text.ActualHeight > 0);
                var content = (FrameworkElement)window.Content;
                var bounds = text.TransformToAncestor(content)
                    .TransformBounds(new Rect(0, 0, text.ActualWidth, text.ActualHeight));
                Assert.True(bounds.Bottom <= content.ActualHeight && bounds.Right <= content.ActualWidth,
                    $"Backup warning is outside the window: {bounds}");
                SaveRender(window, "main-window-backup-warning.png");

                shell.HasBackupAttention = false;
                window.UpdateLayout();
                Assert.False(text.IsVisible);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void SaveRender(Window window, string fileName)
    {
        var output = Environment.GetEnvironmentVariable("ETP_UI_QA_OUTPUT");
        if (string.IsNullOrWhiteSpace(output))
        {
            return;
        }

        var content = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(content.ActualWidth),
            (int)Math.Ceiling(content.ActualHeight),
            96,
            96,
            PixelFormats.Pbgra32);
        bitmap.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(output);
        using var stream = File.Create(Path.Combine(output, fileName));
        encoder.Save(stream);
    }

    private sealed class ShellStub : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _hasBackupAttention;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public object? CurrentViewModel => null;
        public IReadOnlyList<string> AvailableThemes { get; } = ["Dark", "Graphite", "Light", "System"];
        public string SelectedTheme { get; set; } = "Dark";
        public string StatusMessage => "Ready.";
        public string AppVersion => "0.9.13-alpha.1";
        public string PageTitle => "Dashboard";
        public bool IsDashboardSelected => true;
        public bool IsIntakeSelected => false;
        public bool IsReturnsSelected => false;
        public bool IsRecoverySelected => false;
        public bool IsHowToUseSelected => false;
        public bool IsSettingsSelected => false;
        public ICommand NavigateCommand { get; } = new NoOpCommand();
        public ICommand ExportExcelCommand { get; } = new NoOpCommand();
        public string BackupAttentionMessage { get; set; } = string.Empty;

        public bool HasBackupAttention
        {
            get => _hasBackupAttention;
            set
            {
                _hasBackupAttention = value;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(HasBackupAttention)));
            }
        }
    }

    private sealed class NoOpCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
        }
    }
}
