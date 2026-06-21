using DataAnalytics.Models;

namespace DataAnalytics.ViewModels;

public class ReportCenterViewModel
{
    public IReadOnlyList<Dataset> Datasets { get; set; } = [];
    public IReadOnlyList<GeneratedReport> ReportHistory { get; set; } = [];
    public IReadOnlyList<ScheduledReport> ScheduledReports { get; set; } = [];
    public int? SelectedDatasetId { get; set; }
}
