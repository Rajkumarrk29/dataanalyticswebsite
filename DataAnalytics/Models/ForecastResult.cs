namespace DataAnalytics.Models;

public class ForecastResult
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public string Metric { get; set; } = string.Empty;
    public string Range { get; set; } = string.Empty;
    public decimal ConfidenceLevel { get; set; }
    public string ForecastJson { get; set; } = "[]";
    public string Summary { get; set; } = string.Empty;
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}
