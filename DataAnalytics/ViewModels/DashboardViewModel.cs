using DataAnalytics.Models;

namespace DataAnalytics.ViewModels;

public class DashboardViewModel
{
    public int TotalDatasets { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalProfit { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal ProfitMargin { get; set; }
    public decimal GrowthPercentage { get; set; }
    public Dataset? LatestDataset { get; set; }
    public string ForecastSummary { get; set; } = "Upload a dataset to generate forecast guidance.";
    public IReadOnlyList<Dataset> RecentDatasets { get; set; } = [];
    public IReadOnlyList<string> Insights { get; set; } = [];
    public string RevenueTrendJson { get; set; } = "[]";
    public string CategoryBreakdownJson { get; set; } = "[]";
}
