namespace EquipmentTracking.App.Models;

public sealed class RecentTransactionItem
{
    public string TransactionId { get; init; } = string.Empty;
    public string TicketNumber { get; init; } = string.Empty;

    // Unique trailing segment of the 1297 ID (TX-date-time-XXXXXXXX) for compact
    // display; search, scanning, and selection always use the full TransactionId.
    public string ShortTransactionId
    {
        get
        {
            var separator = TransactionId.LastIndexOf('-');
            return separator >= 0 && separator < TransactionId.Length - 1
                ? TransactionId[(separator + 1)..]
                : TransactionId;
        }
    }
    public string CustomerName { get; init; } = string.Empty;
    public string Organization { get; init; } = string.Empty;
    public string Technician { get; init; } = string.Empty;
    public int DeviceCount { get; init; }
    public string StatusSummary { get; init; } = string.Empty;
    public DateTimeOffset IssuedAt { get; init; }
    public DateTimeOffset? ClosedAt { get; init; }
    public bool IsArchived { get; init; }
    public string PdfPath { get; init; } = string.Empty;
    public int ReadyForPickupCount { get; init; }
    public int OutstandingDeviceCount { get; init; }
    // Calendar days since intake for active records; null once archived.
    public int? DaysOpen { get; init; }
    public ShopAgeBand AgeBand { get; init; }

    public string AgeDescription => DaysOpen is { } days
        ? $"{days} day(s) in the shop (colour for {ShopAge.Describe(AgeBand)})"
        : "Archived";

    // Chip hover text: the full (possibly truncated) status list plus its age.
    public string StatusToolTip => $"{StatusSummary}{Environment.NewLine}{AgeDescription}";
}
