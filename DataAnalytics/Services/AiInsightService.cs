namespace DataAnalytics.Services;

public class AiInsightService : IAiInsightService
{
    private readonly IConfiguration _configuration;

    public AiInsightService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<IReadOnlyList<string>> GenerateInsightsAsync(AnalyticsResult analytics, CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Task.FromResult(analytics.Insights);
        }

        // Integration seam: call the configured OpenAI model here in production.
        return Task.FromResult(analytics.Insights);
    }
}
