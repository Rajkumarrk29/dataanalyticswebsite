namespace DataAnalytics.Models;

public class AnalyticsReport
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KpiJson { get; set; } = "{}";
    public string ChartJson { get; set; } = "{}";
    public string InsightsJson { get; set; } = "[]";
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}
