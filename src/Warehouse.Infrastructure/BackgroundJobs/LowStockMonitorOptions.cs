namespace Warehouse.Infrastructure.BackgroundJobs;

public sealed class LowStockMonitorOptions
{
    public const string SectionName = "BackgroundJobs:LowStockMonitor";

    public bool Enabled { get; set; } = true;

    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(1);

    /// <summary>A product at or below this quantity on hand is reported as low on stock.</summary>
    public int Threshold { get; set; } = 10;
}
