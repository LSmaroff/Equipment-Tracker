using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;

namespace EquipmentTracking.Tests;

public sealed class ThemeAndStatusTests
{
    [Theory]
    [InlineData("Dark", "Dark")]
    [InlineData("dark", "Dark")]
    [InlineData("LIGHT", "Light")]
    [InlineData("Graphite", "Graphite")]
    [InlineData(" graphite ", "Graphite")]
    [InlineData("System", "System")]
    [InlineData("", "Dark")]
    [InlineData(null, "Dark")]
    public void ThemeNormalize_ReturnsSupportedValue(string? input, string expected)
    {
        Assert.Equal(expected, ThemeService.Normalize(input));
    }

    [Fact]
    public void GraphiteTheme_IsOfferedAlongsideExistingThemesWithACompletePalette()
    {
        Assert.Equal(new[] { "Dark", "Graphite", "Light", "System" }, new ThemeService().AvailableThemes);

        var dark = ThemeService.PaletteFor("Dark", () => true);
        var graphite = ThemeService.PaletteFor("Graphite", () => false);
        Assert.NotSame(dark, graphite);
        Assert.Equal(dark.Keys.Order(), graphite.Keys.Order());
        Assert.Same(dark, ThemeService.PaletteFor("System", () => true));
        Assert.Same(ThemeService.PaletteFor("Light", () => true), ThemeService.PaletteFor("System", () => false));
    }

    [Theory]
    [InlineData("TX-20260810-143025-A1B2C3D4", "A1B2C3D4")]
    [InlineData("LEGACYID", "LEGACYID")]
    [InlineData("TRAILING-", "TRAILING-")]
    public void ShortTransactionId_ShowsUniqueTrailingSegment(string id, string expected)
    {
        Assert.Equal(expected, new RecentTransactionItem { TransactionId = id }.ShortTransactionId);
    }

    [Fact]
    public void DefaultSettings_UseProfessionalDarkTheme()
    {
        Assert.Equal("Dark", new AppSettings().Theme);
    }

    [Theory]
    [InlineData(DeviceStatusCatalog.InShop)]
    [InlineData(DeviceStatusCatalog.ReImaging)]
    [InlineData(DeviceStatusCatalog.ReadyForPickup)]
    [InlineData(DeviceStatusCatalog.Troubleshooting)]
    public void ActiveStatusCatalog_AcceptsConfiguredStatuses(string status)
    {
        Assert.True(DeviceStatusCatalog.IsValidActiveStatus(status));
    }

    [Fact]
    public void ActiveStatusCatalog_DoesNotTreatReturnedAsActive()
    {
        Assert.False(DeviceStatusCatalog.IsValidActiveStatus(DeviceStatusCatalog.Returned));
    }

    [Fact]
    public void DeviceSearchResult_Status_IsObservable()
    {
        var result = new DeviceSearchResult { Status = DeviceStatusCatalog.InShop };
        string? changedProperty = null;
        result.PropertyChanged += (_, args) => changedProperty = args.PropertyName;

        result.Status = DeviceStatusCatalog.ReadyForPickup;

        Assert.Equal(DeviceStatusCatalog.ReadyForPickup, result.Status);
        Assert.Equal(nameof(DeviceSearchResult.Status), changedProperty);
    }
}
