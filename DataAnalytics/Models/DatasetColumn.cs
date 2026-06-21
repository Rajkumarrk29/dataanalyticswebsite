namespace DataAnalytics.Models;

public class DatasetColumn
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DataType { get; set; } = "Text";
    public int Ordinal { get; set; }
    public bool IsNumeric { get; set; }
    public bool IsDate { get; set; }
}
