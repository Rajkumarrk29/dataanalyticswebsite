namespace DataAnalytics.ViewModels;

public class ChartBuilderRequest
{
    public int DatasetId { get; set; }
    public string XAxis { get; set; } = string.Empty;
    public string YAxis { get; set; } = string.Empty;
    public string Aggregation { get; set; } = "sum";
    public string ChartType { get; set; } = "bar";
}
