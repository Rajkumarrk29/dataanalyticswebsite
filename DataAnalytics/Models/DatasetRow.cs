namespace DataAnalytics.Models;

public class DatasetRow
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public int RowNumber { get; set; }
    public string RawJson { get; set; } = "{}";
}
