namespace EquipmentTracking.App.Models;

public enum ShopAgeBand
{
    None = 0,
    New = 1,
    Average = 2,
    Old = 3,
    TooOld = 4
}

// How long an active 1297 has been in the shop, in calendar days since intake.
// Bands: New 0-7, Average 8-14, Old 15-28, Too old 29+. Archived records have no band.
public static class ShopAge
{
    public const int NewMaxDays = 7;
    public const int AverageMaxDays = 14;
    public const int OldMaxDays = 28;
    public const int OldMinDays = AverageMaxDays + 1;
    public const int TooOldMinDays = OldMaxDays + 1;

    public static ShopAgeBand FromDays(int? daysOpen) => daysOpen switch
    {
        null => ShopAgeBand.None,
        <= NewMaxDays => ShopAgeBand.New,
        <= AverageMaxDays => ShopAgeBand.Average,
        <= OldMaxDays => ShopAgeBand.Old,
        _ => ShopAgeBand.TooOld
    };

    public static string Describe(ShopAgeBand band) => band switch
    {
        ShopAgeBand.New => $"0–{NewMaxDays} days",
        ShopAgeBand.Average => $"{NewMaxDays + 1}–{AverageMaxDays} days",
        ShopAgeBand.Old => $"{OldMinDays}–{OldMaxDays} days",
        ShopAgeBand.TooOld => $"{TooOldMinDays}+ days",
        _ => "Archived"
    };
}
