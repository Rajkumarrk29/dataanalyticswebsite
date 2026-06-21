namespace DataAnalytics.Models;

public enum ReportScheduleFrequency
{
    Daily = 0,
    Weekly = 1,
    Monthly = 2,
    Quarterly = 3
}

public class ScheduledReport
{
    public int Id { get; set; }
    public int DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public GeneratedReportType ReportType { get; set; } = GeneratedReportType.FullPackage;
    public ReportScheduleFrequency Frequency { get; set; } = ReportScheduleFrequency.Monthly;
    public string Recipients { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime NextRunAtUtc { get; set; } = DateTime.UtcNow.AddDays(1);
    public string? CreatedByUserId { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
