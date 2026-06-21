using DataAnalytics.Models;
using DataAnalytics.ViewModels;

namespace DataAnalytics.Services;

public interface IAnalyticsService
{
    Task<AnalyticsResult> AnalyzeAsync(int datasetId);
    Task<IReadOnlyList<ChartPoint>> BuildChartAsync(ChartBuilderRequest request);
    Task<Dictionary<string, string>> AnswerQuestionAsync(int datasetId, string question);
}
