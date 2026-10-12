namespace EquipmentTracking.App.Services;

// Comparison keys for part numbers typed or scanned in different forms.
// "a4th1av", "A4TH-1AV", and "A4TH 1AV" share one key. The base key also drops a
// trailing "#..." option/localization suffix (HP "A4TH1AV#ABA" -> "A4TH1AV").
// Keys are only ever compared for equality; no model is inferred from a prefix.
public static class PartNumberKey
{
    public static string Normalize(string? partNumber)
    {
        return new string((partNumber ?? string.Empty)
            .Where(char.IsLetterOrDigit)
            .Select(char.ToUpperInvariant)
            .ToArray());
    }

    public static string Base(string? partNumber)
    {
        var value = partNumber ?? string.Empty;
        var suffix = value.IndexOf('#');
        return Normalize(suffix > 0 ? value[..suffix] : value);
    }

    public static bool SameKey(string? first, string? second)
    {
        var key = Normalize(first);
        return key.Length > 0 && key == Normalize(second);
    }
}
