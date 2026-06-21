namespace DataAnalytics.Services;

using DataAnalytics.Models;

public interface IReportService
{
    Task<GeneratedReport> GenerateReportAsync(int datasetId, GeneratedReportType reportType, string? userId);
    Task<GeneratedReport> GenerateFullPackageAsync(int datasetId, string? userId);
    Task<string> GeneratePdfReportAsync(int datasetId);
    Task<string> GenerateExcelReportAsync(int datasetId);
    Task<IReadOnlyList<GeneratedReport>> GetHistoryAsync();
    Task<IReadOnlyList<ScheduledReport>> GetSchedulesAsync();
    Task<GeneratedReport?> GetReportAsync(int id);
    Task<GeneratedReport?> CreateShareLinkAsync(int id);
    Task<ScheduledReport> ScheduleAsync(int datasetId, GeneratedReportType reportType, ReportScheduleFrequency frequency, string recipients, string? userId);
    Task DeleteAsync(int id);
}
