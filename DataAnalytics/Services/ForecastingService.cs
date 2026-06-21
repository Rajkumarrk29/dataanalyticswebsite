using DataAnalytics.Data;
using DataAnalytics.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DataAnalytics.Services;

public class ForecastingService : IForecastingService
{
    private readonly ApplicationDbContext _context;
    private readonly IAnalyticsService _analyticsService;

    public ForecastingService(ApplicationDbContext context, IAnalyticsService analyticsService)
    {
        _context = context;
        _analyticsService = analyticsService;
    }

    public async Task<ForecastResult> ForecastAsync(int datasetId, string metric = "Revenue", string range = "3 Months")
    {
        var analytics = await _analyticsService.AnalyzeAsync(datasetId);
        var points = analytics.RevenueTrend;
        var last = points.LastOrDefault()?.Value ?? analytics.Kpis.GetValueOrDefault("TotalRevenue");
        var growth = analytics.Kpis.GetValueOrDefault("GrowthPercentage") / 100m;
        var periods = range switch
        {
            "1 Month" => 1,
            "6 Months" => 6,
            "1 Year" => 12,
            _ => 3
        };

        var forecast = Enumerable.Range(1, periods)
            .Select(index => new ChartPoint($"P+{index}", Math.Round(last * (1 + growth / Math.Max(periods, 1) * index), 2)))
            .ToList();

        var result = new ForecastResult
        {
            DatasetId = datasetId,
            Metric = metric,
            Range = range,
            ConfidenceLevel = points.Count >= 6 ? 86 : 68,
            ForecastJson = JsonSerializer.Serialize(forecast),
            Summary = $"{metric} forecast generated for {range} using observed trend growth."
        };

        _context.ForecastResults.Add(result);
        await _context.SaveChangesAsync();
        return await _context.ForecastResults.AsNoTracking().FirstAsync(x => x.Id == result.Id);
    }
}
