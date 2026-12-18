using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EquipmentTracking.App.Views;

namespace EquipmentTracking.Tests;

public sealed class RequiredFieldMarkerTests
{
    [Fact]
    public void IntakeMarksEveryRequiredFieldWithARedStarAndPhoneIsTenPercentLarger()
    {
        WpfUiTestHost.Run(() =>
        {
            var intake = new IntakeView();
            var window = new Window
            {
                Content = intake,
                Width = 1280,
                Height = 1400,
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

                var stars = new Dictionary<string, Run>(StringComparer.Ordinal);
                var labels = new HashSet<string>(StringComparer.Ordinal);
                foreach (var block in Descendants<TextBlock>(intake))
                {
                    var runs = block.Inlines.OfType<Run>().ToArray();
                    labels.Add(runs.Length > 0 ? runs[0].Text : block.Text);
                    if (runs.Length == 2 && runs[1].Text == " *")
                    {
                        stars[runs[0].Text] = runs[1];
                    }
                }

                string[] required =
                [
                    "Part number", "Serial number", "Technician name and grade",
                    "First name", "Last name", "Duty phone", "Organization", "Ticket number"
                ];
                Assert.Equal(required.OrderBy(x => x), stars.Keys.OrderBy(x => x));
                foreach (var optional in new[] { "Rank", "Middle initial", "Customer CAC certificate", "Model name", "Asset tag" })
                {
                    Assert.Contains(optional, labels);
                    Assert.DoesNotContain(optional, stars.Keys);
                }

                var danger = ((SolidColorBrush)intake.FindResource("DangerBrush")).Color;
                foreach (var (label, star) in stars)
                {
                    Assert.Equal(danger, ((SolidColorBrush)star.Foreground).Color);
                    var expected = label == "Duty phone" ? 13 * 1.1 : 13;
                    Assert.Equal(expected, star.FontSize, precision: 6);
                }

                // The larger phone star must not push the phone box below its row.
                double TopOf(string automationName) => Descendants<TextBox>(intake)
                    .Single(box => System.Windows.Automation.AutomationProperties.GetName(box) == automationName)
                    .TransformToAncestor(intake).Transform(new Point(0, 0)).Y;
                Assert.Equal(TopOf("Customer last name"), TopOf("Duty phone"), precision: 1);

                SaveRender(intake, "intake-required-stars.png");
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Descendants<T>(child))
            {
                yield return nested;
            }
        }
    }

    private static void SaveRender(FrameworkElement content, string fileName)
    {
        var output = Environment.GetEnvironmentVariable("ETP_UI_QA_OUTPUT");
        if (string.IsNullOrWhiteSpace(output))
        {
            return;
        }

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
}
