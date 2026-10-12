using EquipmentTracking.App.Models;
using EquipmentTracking.App.Services;

namespace EquipmentTracking.Tests;

public sealed class CatalogSuggestionRankerTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 11, 12, 0, 0, TimeSpan.Zero);

    private static readonly ModelCatalogEntry[] Catalog =
    [
        Entry("A4TH1AV", "HP EliteBook 645", Now.AddDays(-30)),
        Entry("8A3-HP", "HP EliteBook 830 G8", Now.AddDays(-1)),
        Entry("DELL-7420", "Dell Latitude 7420", Now.AddDays(-2)),
        Entry("XHP-DOCK", "Thunderbolt Dock", Now)
    ];

    [Fact]
    public void Rank_PrefersPrefixMatchesThenMostRecentlyUsed()
    {
        var results = CatalogSuggestionRanker.Rank(Catalog, "hp", CatalogSuggestionField.ModelName);

        Assert.Equal(
            new[] { "HP EliteBook 830 G8", "HP EliteBook 645" },
            results.Select(entry => entry.ModelName));
    }

    [Fact]
    public void Rank_SearchesOnlyTheFieldBeingTyped()
    {
        var partResults = CatalogSuggestionRanker.Rank(Catalog, "HP", CatalogSuggestionField.PartNumber);

        // Prefix "HP" matches no part number, so contains-matches are ordered by recent use.
        Assert.Equal(new[] { "XHP-DOCK", "8A3-HP" }, partResults.Select(entry => entry.PartNumber));
    }

    [Fact]
    public void Rank_RequiresTwoCharactersAndSkipsTheRowsExistingPair()
    {
        Assert.Empty(CatalogSuggestionRanker.Rank(Catalog, " h ", CatalogSuggestionField.ModelName));

        var results = CatalogSuggestionRanker.Rank(
            Catalog,
            "A4TH1AV",
            CatalogSuggestionField.PartNumber,
            currentPartNumber: "a4th1av",
            currentModelName: "HP EliteBook 645");
        Assert.Empty(results);
    }

    [Fact]
    public void Rank_LimitsSuggestionCount()
    {
        var many = Enumerable.Range(1, 20)
            .Select(index => Entry($"PN-{index:D2}", $"Model {index}", Now.AddMinutes(index)));

        Assert.Equal(
            CatalogSuggestionRanker.MaximumSuggestions,
            CatalogSuggestionRanker.Rank(many, "PN", CatalogSuggestionField.PartNumber).Count);
    }

    private static ModelCatalogEntry Entry(string part, string model, DateTimeOffset lastUsed) => new()
    {
        PartNumber = part,
        ModelName = model,
        CreatedAt = lastUsed,
        UpdatedAt = lastUsed,
        LastUsedAt = lastUsed,
        UseCount = 1
    };
}
