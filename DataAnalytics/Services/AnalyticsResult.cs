namespace DataAnalytics.Services;

public record ChartPoint(string Label, decimal Value);
public record ScatterPoint(decimal X, decimal Y);

public class AnalyticsResult
{
    public Dictionary<string, decimal> Kpis { get; init; } = [];
    public IReadOnlyList<ChartPoint> RevenueTrend { get; init; } = [];
    public IReadOnlyList<ChartPoint> DepartmentPerformance { get; init; } = [];
    public IReadOnlyList<ChartPoint> CategoryBreakdown { get; init; } = [];
    public IReadOnlyList<ScatterPoint> ProfitVsRevenue { get; init; } = [];
    public IReadOnlyList<string> Insights { get; init; } = [];
}
