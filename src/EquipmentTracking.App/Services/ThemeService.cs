using System.Windows;
using System.Windows.Media;

namespace EquipmentTracking.App.Services;

#pragma warning disable WPF0001
public sealed class ThemeService
{
    private static readonly IReadOnlyDictionary<string, string> LightColors =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AppBackgroundBrush"] = "#F5F6F8",
            ["NavigationBackgroundBrush"] = "#EDEFF2",
            ["SurfaceBrush"] = "#FFFFFF",
            ["SurfaceSecondaryBrush"] = "#F8F9FA",
            ["SurfaceTertiaryBrush"] = "#EEF0F3",
            ["InputSurfaceBrush"] = "#FFFFFF",
            ["HoverSurfaceBrush"] = "#F1F3F5",
            ["BorderNeutralBrush"] = "#E1E4E8",
            ["BorderStrongBrush"] = "#C3C8CF",
            ["TextPrimaryBrush"] = "#15181D",
            ["TextSecondaryBrush"] = "#4A515C",
            ["TextMutedBrush"] = "#646C78",
            ["TextDisabledBrush"] = "#9AA1AB",
            ["AccentBrush"] = "#1F5FCC",
            ["AccentFillBrush"] = "#1F5FCC",
            ["AccentHoverBrush"] = "#1A51AE",
            ["AccentPressedBrush"] = "#154391",
            ["AccentLightBrush"] = "#EAF1FD",
            ["SelectionBrush"] = "#DCE8FC",
            ["SameTransactionBrush"] = "#EEF4FE",
            ["FocusBrush"] = "#1F5FCC",
            ["SuccessBrush"] = "#1B7A43",
            ["SuccessSurfaceBrush"] = "#E7F5ED",
            ["WarningBrush"] = "#8A5A00",
            ["WarningSurfaceBrush"] = "#FCF2DC",
            ["DangerBrush"] = "#B42318",
            ["DangerSurfaceBrush"] = "#FDECEA",
            ["InfoBrush"] = "#1F5FCC",
            ["InfoSurfaceBrush"] = "#EAF1FD",
            ["OverlayBrush"] = "#7A0B1220",
            ["ButtonTextOnAccentBrush"] = "#FFFFFF"
        };

    // Concept: neutral graphite surfaces; blue is reserved for actions, focus, and selection.
    private static readonly IReadOnlyDictionary<string, string> DarkColors =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AppBackgroundBrush"] = "#0F1115",
            ["NavigationBackgroundBrush"] = "#0B0D10",
            ["SurfaceBrush"] = "#16191E",
            ["SurfaceSecondaryBrush"] = "#1B1F25",
            ["SurfaceTertiaryBrush"] = "#232830",
            ["InputSurfaceBrush"] = "#111418",
            ["HoverSurfaceBrush"] = "#1F242B",
            ["BorderNeutralBrush"] = "#262B33",
            ["BorderStrongBrush"] = "#3A414C",
            ["TextPrimaryBrush"] = "#E8EAED",
            ["TextSecondaryBrush"] = "#B4BAC3",
            ["TextMutedBrush"] = "#8B93A0",
            ["TextDisabledBrush"] = "#6B7380",
            ["AccentBrush"] = "#7AA7FF",
            ["AccentFillBrush"] = "#2F6BDE",
            ["AccentHoverBrush"] = "#2A5FC6",
            ["AccentPressedBrush"] = "#2453AD",
            ["AccentLightBrush"] = "#17233A",
            ["SelectionBrush"] = "#1C2A42",
            ["SameTransactionBrush"] = "#18243A",
            ["FocusBrush"] = "#8DB4FF",
            ["SuccessBrush"] = "#5CC98A",
            ["SuccessSurfaceBrush"] = "#13261C",
            ["WarningBrush"] = "#E8B04B",
            ["WarningSurfaceBrush"] = "#2A2113",
            ["DangerBrush"] = "#F07A73",
            ["DangerSurfaceBrush"] = "#2D1A1C",
            ["InfoBrush"] = "#7AA7FF",
            ["InfoSurfaceBrush"] = "#17233A",
            ["OverlayBrush"] = "#A6000000",
            ["ButtonTextOnAccentBrush"] = "#FFFFFF"
        };

    // Neutral charcoal dark palette with a teal accent; same layout and controls as Dark.
    private static readonly IReadOnlyDictionary<string, string> GraphiteColors =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AppBackgroundBrush"] = "#121417",
            ["NavigationBackgroundBrush"] = "#181B20",
            ["SurfaceBrush"] = "#1E2228",
            ["SurfaceSecondaryBrush"] = "#252A31",
            ["SurfaceTertiaryBrush"] = "#2E343C",
            ["InputSurfaceBrush"] = "#16191E",
            ["HoverSurfaceBrush"] = "#2A3038",
            ["BorderNeutralBrush"] = "#3A414B",
            ["BorderStrongBrush"] = "#56606C",
            ["TextPrimaryBrush"] = "#F2F4F5",
            ["TextSecondaryBrush"] = "#C5CBD2",
            ["TextMutedBrush"] = "#9AA3AD",
            ["TextDisabledBrush"] = "#78818B",
            ["AccentBrush"] = "#4FD1C5",
            ["AccentFillBrush"] = "#0F766E",
            ["AccentHoverBrush"] = "#115E59",
            ["AccentPressedBrush"] = "#134E4A",
            ["AccentLightBrush"] = "#12302E",
            ["SelectionBrush"] = "#1D3B3A",
            ["SameTransactionBrush"] = "#183331",
            ["FocusBrush"] = "#5EEAD4",
            ["SuccessBrush"] = "#6BD68A",
            ["SuccessSurfaceBrush"] = "#183324",
            ["WarningBrush"] = "#F5B65A",
            ["WarningSurfaceBrush"] = "#3A2C17",
            ["DangerBrush"] = "#FF8A80",
            ["DangerSurfaceBrush"] = "#3D2224",
            ["InfoBrush"] = "#67C8FF",
            ["InfoSurfaceBrush"] = "#13304A",
            ["OverlayBrush"] = "#A6000000",
            ["ButtonTextOnAccentBrush"] = "#FFFFFF"
        };

    public IReadOnlyList<string> AvailableThemes { get; } = ["Dark", "Graphite", "Light", "System"];

    public void Apply(string? themeName)
    {
        var normalized = Normalize(themeName);
        Application.Current.ThemeMode = normalized switch
        {
            "Light" => ThemeMode.Light,
            "System" => ThemeMode.System,
            _ => ThemeMode.Dark
        };

        ApplyColors(PaletteFor(normalized, IsWindowsDarkMode));
    }

    public static IReadOnlyDictionary<string, string> PaletteFor(string normalizedTheme, Func<bool> isWindowsDarkMode)
    {
        return normalizedTheme switch
        {
            "Graphite" => GraphiteColors,
            "Light" => LightColors,
            "System" => isWindowsDarkMode() ? DarkColors : LightColors,
            _ => DarkColors
        };
    }

    public static string Normalize(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "light" => "Light",
            "graphite" => "Graphite",
            "system" => "System",
            _ => "Dark"
        };
    }

    private static void ApplyColors(IReadOnlyDictionary<string, string> colors)
    {
        foreach (var pair in colors)
        {
            var brush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(pair.Value));
            ReplaceResource(Application.Current.Resources, pair.Key, brush);
        }
    }

    private static bool ReplaceResource(
        ResourceDictionary dictionary,
        string key,
        SolidColorBrush brush)
    {
        if (dictionary.Contains(key))
        {
            dictionary[key] = brush;
            return true;
        }

        foreach (var mergedDictionary in dictionary.MergedDictionaries)
        {
            if (ReplaceResource(mergedDictionary, key, brush))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWindowsDarkMode()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return true;
        }
    }
}
#pragma warning restore WPF0001
