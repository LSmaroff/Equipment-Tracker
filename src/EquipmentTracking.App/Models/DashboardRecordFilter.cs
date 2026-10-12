namespace EquipmentTracking.App.Models;

public enum DashboardRecordFilter
{
    All = 0,
    ReadyForPickup = 1,
    // Active 1297s at least ShopAge.OldMinDays old (Old and Too old bands).
    Old = 2,
    // Active 1297s at least ShopAge.TooOldMinDays old.
    TooOld = 3
}
