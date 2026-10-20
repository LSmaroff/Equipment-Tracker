namespace EquipmentTracking.App.Services;

// Fallback model lookup used when a part number has no exact operator-catalog
// entry. Matches are by equal PartNumberKey only, never by prefix:
//   1. catalog entries whose normalized part matches (most recently used wins),
//   2. saved devices whose normalized part matches, if they agree on one model,
//   3. the same two steps on the base key (option suffix such as "#ABA" removed),
//      accepted only when every match agrees on a single model.
public static class ModelNameResolver
{
    public sealed record CatalogMapping(string PartNumber, string ModelName, DateTimeOffset LastUsedAt);

    public sealed record HistoryMapping(string PartNumber, string ModelName);

    public static string? Resolve(
        string? partNumber,
        IEnumerable<CatalogMapping> catalog,
        IEnumerable<HistoryMapping> history)
    {
        var key = PartNumberKey.Normalize(partNumber);
        if (key.Length == 0)
        {
            return null;
        }

        // A "model" equal to a part number (legacy rows stored the part number in
        // Model) is never a usable name, for that part or any variant of it.
        var catalogItems = catalog
            .Where(item => IsModelName(item.ModelName, item.PartNumber, partNumber))
            .ToArray();
        var historyItems = history
            .Where(item => IsModelName(item.ModelName, item.PartNumber, partNumber))
            .ToArray();

        var catalogMatches = catalogItems
            .Where(item => PartNumberKey.Normalize(item.PartNumber) == key)
            .ToArray();
        if (catalogMatches.Length > 0)
        {
            return catalogMatches
                .OrderByDescending(item => item.LastUsedAt)
                .First()
                .ModelName.Trim();
        }

        var historyModel = SingleModel(historyItems
            .Where(item => PartNumberKey.Normalize(item.PartNumber) == key)
            .Select(item => item.ModelName));
        if (historyModel is not null)
        {
            return historyModel;
        }

        var baseKey = PartNumberKey.Base(partNumber);
        if (baseKey.Length == 0)
        {
            return null;
        }

        var baseModels = catalogItems
            .Where(item => PartNumberKey.Base(item.PartNumber) == baseKey)
            .Select(item => item.ModelName)
            .Concat(historyItems
                .Where(item => PartNumberKey.Base(item.PartNumber) == baseKey)
                .Select(item => item.ModelName));
        return SingleModel(baseModels);
    }

    private static bool IsModelName(string? model, string? itsPart, string? requestedPart)
    {
        var key = PartNumberKey.Normalize(model);
        return key.Length > 0 &&
               key != PartNumberKey.Normalize(itsPart) &&
               key != PartNumberKey.Normalize(requestedPart) &&
               PartNumberKey.Base(model) != PartNumberKey.Base(requestedPart);
    }

    private static string? SingleModel(IEnumerable<string> models)
    {
        var distinct = models
            .Select(model => model.Trim())
            .Where(model => model.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .ToArray();
        return distinct.Length == 1 ? distinct[0] : null;
    }
}
