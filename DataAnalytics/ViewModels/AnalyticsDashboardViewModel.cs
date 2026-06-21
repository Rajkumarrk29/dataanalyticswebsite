using DataAnalytics.Models;

namespace DataAnalytics.ViewModels;

public class AnalyticsDashboardViewModel
{
    public Dataset? Dataset { get; set; }
    public IReadOnlyList<Dataset> Datasets { get; set; } = [];
    public IReadOnlyList<string> NumericColumns { get; set; } = [];
    public IReadOnlyList<string> DateColumns { get; set; } = [];
    public IReadOnlyList<string> TextColumns { get; set; } = [];
    public Dictionary<string, decimal> Kpis { get; set; } = [];
    public IReadOnlyList<string> Insights { get; set; } = [];
    public string RevenueTrendJson { get; set; } = "[]";
    public string DepartmentPerformanceJson { get; set; } = "[]";
    public string CategoryBreakdownJson { get; set; } = "[]";
    public string ScatterJson { get; set; } = "[]";
    public ForecastResult? Forecast { get; set; }
}
