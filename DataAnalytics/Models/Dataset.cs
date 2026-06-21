namespace DataAnalytics.Models;

public enum DatasetStatus
{
    Uploaded = 0,
    Analyzed = 1,
    Failed = 2
}

public class Dataset
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public DateTime UploadDateUtc { get; set; } = DateTime.UtcNow;
    public int TotalRows { get; set; }
    public int TotalColumns { get; set; }
    public DatasetStatus Status { get; set; } = DatasetStatus.Uploaded;
    public string? OwnerId { get; set; }
    public ApplicationUser? Owner { get; set; }
    public ICollection<DatasetColumn> Columns { get; set; } = new List<DatasetColumn>();
    public ICollection<DatasetRow> Rows { get; set; } = new List<DatasetRow>();
    public ICollection<AnalyticsReport> AnalyticsReports { get; set; } = new List<AnalyticsReport>();
    public ICollection<ForecastResult> ForecastResults { get; set; } = new List<ForecastResult>();
}
