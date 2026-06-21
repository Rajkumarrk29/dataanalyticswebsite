namespace DataAnalytics.Services;

public interface IAiInsightService
{
    Task<IReadOnlyList<string>> GenerateInsightsAsync(AnalyticsResult analytics, CancellationToken cancellationToken = default);
}
