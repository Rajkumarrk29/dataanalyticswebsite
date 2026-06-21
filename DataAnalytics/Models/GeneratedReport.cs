namespace DataAnalytics.Models;

public enum GeneratedReportType
{
    ExecutiveSummary = 0,
    BoardMeeting = 1,
    Pdf = 2,
    Word = 3,
    PowerPoint = 4,
    FullPackage = 5
}

public enum ReportStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3
}

public class GeneratedReport
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public string ReportName { get; set; } = string.Empty;
    public GeneratedReportType ReportType { get; set; }
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = "application/octet-stream";
    public string? GeneratedByUserId { get; set; }
    public ApplicationUser? GeneratedByUser { get; set; }
    public string? ShareToken { get; set; }
    public DateTime? ShareExpiresAtUtc { get; set; }
    public DateTime GeneratedDateUtc { get; set; } = DateTime.UtcNow;
    public string Notes { get; set; } = string.Empty;
}
