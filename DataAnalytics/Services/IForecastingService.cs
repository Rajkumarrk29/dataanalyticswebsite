using DataAnalytics.Models;

namespace DataAnalytics.Services;

public interface IForecastingService
{
    Task<ForecastResult> ForecastAsync(int datasetId, string metric = "Revenue", string range = "3 Months");
}
