using EquipmentTracking.App.Models;

namespace EquipmentTracking.App.Services;

public enum CatalogSuggestionField
{
    PartNumber,
    ModelName
}

public static class CatalogSuggestionRanker
{
    public const int MinimumQueryLength = 2;
    public const int MaximumSuggestions = 8;

    // Orders operator-catalog entries for the intake field being typed: values
    // that start with the typed text come first, then values that contain it,
    // then the most recently used. An entry the row already matches exactly is
    // not suggested again.
    public static IReadOnlyList<ModelCatalogEntry> Rank(
        IEnumerable<ModelCatalogEntry> entries,
        string? typedText,
        CatalogSuggestionField field,
        string? currentPartNumber = null,
        string? currentModelName = null)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var query = typedText?.Trim() ?? string.Empty;
        if (query.Length < MinimumQueryLength)
        {
            return [];
        }

        var part = currentPartNumber?.Trim() ?? string.Empty;
        var model = currentModelName?.Trim() ?? string.Empty;
        return entries
            .Select(entry => new
            {
                Entry = entry,
                Value = field == CatalogSuggestionField.PartNumber ? entry.PartNumber : entry.ModelName
            })
            .Where(item => item.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Where(item =>
                !string.Equals(item.Entry.PartNumber, part, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(item.Entry.ModelName, model, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(item => item.Value.StartsWith(query, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(item => item.Entry.LastUsedAt)
            .ThenBy(item => item.Value, StringComparer.OrdinalIgnoreCase)
            .Select(item => item.Entry)
            .Take(MaximumSuggestions)
            .ToArray();
    }
}
