using DataAnalytics.Services;
using DataAnalytics.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DataAnalytics.Controllers;

public class HomeController : Controller
{
    private readonly IDatasetService _datasetService;
    private readonly IAnalyticsService _analyticsService;

    public HomeController(IDatasetService datasetService, IAnalyticsService analyticsService)
    {
        _datasetService = datasetService;
        _analyticsService = analyticsService;
    }

    public async Task<IActionResult> Index()
    {
        var datasets = await _datasetService.GetDatasetsAsync();
        var latest = datasets.FirstOrDefault();
        var model = new DashboardViewModel
        {
            TotalDatasets = datasets.Count,
            LatestDataset = latest,
            RecentDatasets = datasets.Take(6).ToList()
        };

        if (latest is not null)
        {
            var analytics = await _analyticsService.AnalyzeAsync(latest.Id);
            model.TotalRevenue = analytics.Kpis.GetValueOrDefault("TotalRevenue");
            model.TotalProfit = analytics.Kpis.GetValueOrDefault("TotalProfit");
            model.TotalExpenses = analytics.Kpis.GetValueOrDefault("TotalExpenses");
            model.ProfitMargin = analytics.Kpis.GetValueOrDefault("ProfitMargin");
            model.GrowthPercentage = analytics.Kpis.GetValueOrDefault("GrowthPercentage");
            model.Insights = analytics.Insights;
            model.RevenueTrendJson = JsonSerializer.Serialize(analytics.RevenueTrend);
            model.CategoryBreakdownJson = JsonSerializer.Serialize(analytics.CategoryBreakdown);
        }

        return View(model);
    }
}
