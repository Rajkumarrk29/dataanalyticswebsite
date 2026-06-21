using DataAnalytics.Models;

namespace DataAnalytics.ViewModels;

public class DatasetPreviewViewModel
{
    public Dataset Dataset { get; set; } = new();
    public IReadOnlyList<string> Columns { get; set; } = [];
    public IReadOnlyList<Dictionary<string, string>> Rows { get; set; } = [];
}
