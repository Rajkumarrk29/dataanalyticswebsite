using DataAnalytics.Services;
using DataAnalytics.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace DataAnalytics.Controllers;

[Authorize]
public class AnalyticsController : Controller
{
    private readonly IDatasetService _datasetService;
    private readonly IAnalyticsService _analyticsService;
    private readonly IForecastingService _forecastingService;

    public AnalyticsController(IDatasetService datasetService, IAnalyticsService analyticsService, IForecastingService forecastingService)
    {
        _datasetService = datasetService;
        _analyticsService = analyticsService;
        _forecastingService = forecastingService;
    }

    public async Task<IActionResult> Index(int? id)
    {
        var datasets = await _datasetService.GetDatasetsAsync();
        var selectedId = id ?? datasets.FirstOrDefault()?.Id;
        var selected = selectedId.HasValue ? await _datasetService.GetDatasetAsync(selectedId.Value) : null;
        var model = new AnalyticsDashboardViewModel { Datasets = datasets, Dataset = selected };

        if (selected is not null)
        {
            var analytics = await _analyticsService.AnalyzeAsync(selected.Id);
            model.Kpis = analytics.Kpis;
            model.Insights = analytics.Insights;
            model.NumericColumns = selected.Columns.Where(x => x.IsNumeric).Select(x => x.Name).ToList();
            model.DateColumns = selected.Columns.Where(x => x.IsDate).Select(x => x.Name).ToList();
            model.TextColumns = selected.Columns.Where(x => !x.IsNumeric && !x.IsDate).Select(x => x.Name).ToList();
            model.RevenueTrendJson = JsonSerializer.Serialize(analytics.RevenueTrend);
            model.DepartmentPerformanceJson = JsonSerializer.Serialize(analytics.DepartmentPerformance);
            model.CategoryBreakdownJson = JsonSerializer.Serialize(analytics.CategoryBreakdown);
            model.ScatterJson = JsonSerializer.Serialize(analytics.ProfitVsRevenue);
            model.Forecast = await _forecastingService.ForecastAsync(selected.Id);
        }

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> BuildChart([FromBody] ChartBuilderRequest request)
    {
        var data = await _analyticsService.BuildChartAsync(request);
        return Json(data);
    }
}
