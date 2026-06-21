using DataAnalytics.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.Json;
using DataAnalytics.Models;
using DataAnalytics.ViewModels;

namespace DataAnalytics.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly ApplicationDbContext _context;

    public AnalyticsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AnalyticsResult> AnalyzeAsync(int datasetId)
    {
        var dataset = await LoadDatasetAsync(datasetId);
        if (dataset is null)
        {
            return new AnalyticsResult();
        }

        var rows = DeserializeRows(dataset.Rows);
        var revenueColumn = FindColumn(dataset, "revenue", "sales", "income", "amount");
        var profitColumn = FindColumn(dataset, "profit", "margin");
        var expenseColumn = FindColumn(dataset, "expense", "cost", "spend");
        var dateColumn = dataset.Columns.FirstOrDefault(x => x.IsDate)?.Name;
        var categoryColumn = FindColumn(dataset, "category", "product", "department", "region") ?? dataset.Columns.FirstOrDefault(x => !x.IsNumeric && !x.IsDate)?.Name;

        var revenue = Sum(rows, revenueColumn);
        var profit = Sum(rows, profitColumn);
        var expenses = Sum(rows, expenseColumn);
        if (profit == 0 && revenue > 0 && expenses > 0)
        {
            profit = revenue - expenses;
        }

        var revenueTrend = GroupByDate(rows, dateColumn, revenueColumn);
        var growth = CalculateGrowth(revenueTrend);
        var kpis = new Dictionary<string, decimal>
        {
            ["TotalRevenue"] = revenue,
            ["TotalProfit"] = profit,
            ["TotalExpenses"] = expenses,
            ["ProfitMargin"] = revenue == 0 ? 0 : Math.Round(profit / revenue * 100, 2),
            ["GrowthPercentage"] = growth
        };

        var categoryBreakdown = GroupByText(rows, categoryColumn, revenueColumn);
        var result = new AnalyticsResult
        {
            Kpis = kpis,
            RevenueTrend = revenueTrend,
            DepartmentPerformance = GroupByText(rows, FindColumn(dataset, "department", "team", "business unit") ?? categoryColumn, profitColumn ?? revenueColumn),
            CategoryBreakdown = categoryBreakdown,
            ProfitVsRevenue = BuildScatter(rows, revenueColumn, profitColumn),
            Insights = BuildInsights(kpis, categoryBreakdown, revenueTrend)
        };

        dataset.Status = DatasetStatus.Analyzed;
        await _context.SaveChangesAsync();
        return result;
    }

    public async Task<IReadOnlyList<ChartPoint>> BuildChartAsync(ChartBuilderRequest request)
    {
        var dataset = await LoadDatasetAsync(request.DatasetId);
        if (dataset is null || string.IsNullOrWhiteSpace(request.XAxis) || string.IsNullOrWhiteSpace(request.YAxis))
        {
            return [];
        }

        var rows = DeserializeRows(dataset.Rows);
        var groups = rows
            .Where(row => row.ContainsKey(request.XAxis))
            .GroupBy(row => row[request.XAxis])
            .Select(group =>
            {
                var values = group.Select(row => GetDecimal(row, request.YAxis)).ToList();
                var value = request.Aggregation.ToLowerInvariant() switch
                {
                    "avg" => values.Count == 0 ? 0 : values.Average(),
                    "count" => values.Count,
                    "min" => values.Count == 0 ? 0 : values.Min(),
                    "max" => values.Count == 0 ? 0 : values.Max(),
                    _ => values.Sum()
                };
                return new ChartPoint(string.IsNullOrWhiteSpace(group.Key) ? "Unassigned" : group.Key, Math.Round(value, 2));
            })
            .OrderByDescending(x => x.Value)
            .Take(20)
            .ToList();

        return groups;
    }

    public async Task<Dictionary<string, string>> AnswerQuestionAsync(int datasetId, string question)
    {
        var dataset = await LoadDatasetAsync(datasetId);
        if (dataset is null)
        {
            return new Dictionary<string, string> { ["answer"] = "Select a dataset before asking a question." };
        }

        var rows = DeserializeRows(dataset.Rows);
        var lower = question.ToLowerInvariant();
        var revenueColumn = FindColumn(dataset, "revenue", "sales", "amount");
        var profitColumn = FindColumn(dataset, "profit");
        var regionColumn = FindColumn(dataset, "region", "country", "state");
        var customerColumn = FindColumn(dataset, "customer", "client");
        var dateColumn = dataset.Columns.FirstOrDefault(x => x.IsDate)?.Name;

        if (lower.Contains("highest") && lower.Contains("year") && dateColumn is not null)
        {
            var point = rows.GroupBy(row => DateTime.TryParse(row.GetValueOrDefault(dateColumn), out var date) ? date.Year.ToString(CultureInfo.InvariantCulture) : "Unknown")
                .Select(group => new ChartPoint(group.Key, group.Sum(row => GetDecimal(row, revenueColumn))))
                .OrderByDescending(x => x.Value)
                .FirstOrDefault();
            return new Dictionary<string, string> { ["answer"] = point is null ? "I could not identify a year column." : $"{point.Label} has the highest revenue at {point.Value:C0}." };
        }

        if (lower.Contains("region") && regionColumn is not null)
        {
            var point = GroupByText(rows, regionColumn, revenueColumn).FirstOrDefault();
            return new Dictionary<string, string> { ["answer"] = point is null ? "No regional data was found." : $"{point.Label} performs best with {point.Value:C0} in revenue." };
        }

        if (lower.Contains("top") && customerColumn is not null)
        {
            var top = string.Join(", ", GroupByText(rows, customerColumn, revenueColumn).Take(5).Select(x => x.Label));
            return new Dictionary<string, string> { ["answer"] = $"Top customers: {top}." };
        }

        if (lower.Contains("average") && profitColumn is not null)
        {
            var values = rows.Select(row => GetDecimal(row, profitColumn)).Where(x => x != 0).ToList();
            var average = values.Count == 0 ? 0 : values.Average();
            return new Dictionary<string, string> { ["answer"] = $"Average profit is {average:C2}." };
        }

        var analysis = await AnalyzeAsync(datasetId);
        return new Dictionary<string, string>
        {
            ["answer"] = analysis.Insights.FirstOrDefault() ?? "The dataset is ready. Try asking about revenue, regions, customers, or average profit."
        };
    }

    private async Task<Dataset?> LoadDatasetAsync(int datasetId) =>
        await _context.Datasets
            .Include(x => x.Columns)
            .Include(x => x.Rows)
            .FirstOrDefaultAsync(x => x.Id == datasetId);

    private static List<Dictionary<string, string>> DeserializeRows(IEnumerable<DatasetRow> rows) =>
        rows.Select(row => JsonSerializer.Deserialize<Dictionary<string, string>>(row.RawJson) ?? []).ToList();

    private static string? FindColumn(Dataset dataset, params string[] candidates) =>
        dataset.Columns.FirstOrDefault(column => candidates.Any(candidate => column.Name.Contains(candidate, StringComparison.OrdinalIgnoreCase)))?.Name;

    private static decimal Sum(IEnumerable<Dictionary<string, string>> rows, string? column) =>
        string.IsNullOrWhiteSpace(column) ? 0 : rows.Sum(row => GetDecimal(row, column));

    private static decimal GetDecimal(IReadOnlyDictionary<string, string> row, string? column)
    {
        if (string.IsNullOrWhiteSpace(column) || !row.TryGetValue(column, out var value))
        {
            return 0;
        }

        value = value.Replace("$", string.Empty).Replace(",", string.Empty).Trim();
        return decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
    }

    private static IReadOnlyList<ChartPoint> GroupByDate(IEnumerable<Dictionary<string, string>> rows, string? dateColumn, string? valueColumn)
    {
        if (dateColumn is null || valueColumn is null)
        {
            return [];
        }

        return rows
            .Where(row => DateTime.TryParse(row.GetValueOrDefault(dateColumn), out _))
            .GroupBy(row => DateTime.Parse(row[dateColumn]).ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Select(group => new ChartPoint(group.Key, Math.Round(group.Sum(row => GetDecimal(row, valueColumn)), 2)))
            .OrderBy(x => x.Label)
            .ToList();
    }

    private static IReadOnlyList<ChartPoint> GroupByText(IEnumerable<Dictionary<string, string>> rows, string? textColumn, string? valueColumn)
    {
        if (textColumn is null || valueColumn is null)
        {
            return [];
        }

        return rows
            .GroupBy(row => row.GetValueOrDefault(textColumn, "Unassigned"))
            .Select(group => new ChartPoint(string.IsNullOrWhiteSpace(group.Key) ? "Unassigned" : group.Key, Math.Round(group.Sum(row => GetDecimal(row, valueColumn)), 2)))
            .OrderByDescending(x => x.Value)
            .Take(12)
            .ToList();
    }

    private static IReadOnlyList<ScatterPoint> BuildScatter(IEnumerable<Dictionary<string, string>> rows, string? revenueColumn, string? profitColumn)
    {
        if (revenueColumn is null || profitColumn is null)
        {
            return [];
        }

        return rows.Select(row => new ScatterPoint(GetDecimal(row, revenueColumn), GetDecimal(row, profitColumn)))
            .Where(point => point.X != 0 || point.Y != 0)
            .Take(250)
            .ToList();
    }

    private static decimal CalculateGrowth(IReadOnlyList<ChartPoint> trend)
    {
        if (trend.Count < 2 || trend.First().Value == 0)
        {
            return 0;
        }

        return Math.Round((trend.Last().Value - trend.First().Value) / trend.First().Value * 100, 2);
    }

    private static IReadOnlyList<string> BuildInsights(Dictionary<string, decimal> kpis, IReadOnlyList<ChartPoint> categories, IReadOnlyList<ChartPoint> trend)
    {
        var insights = new List<string>();
        if (kpis["GrowthPercentage"] != 0)
        {
            insights.Add($"Revenue changed by {kpis["GrowthPercentage"]}% across the observed period.");
        }

        if (kpis["ProfitMargin"] != 0)
        {
            insights.Add($"Profit margin is {kpis["ProfitMargin"]}%, giving management a clear benchmark for operating efficiency.");
        }

        if (categories.FirstOrDefault() is { } top)
        {
            insights.Add($"{top.Label} is the top-performing segment with {top.Value:C0}.");
        }

        if (trend.Count >= 4)
        {
            insights.Add("The revenue trend has enough history to support short-term forecasting.");
        }

        return insights.Count == 0 ? ["Upload columns named revenue, profit, expense, category, region, or date to unlock richer insights."] : insights;
    }
}
