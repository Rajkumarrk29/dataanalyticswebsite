using DataAnalytics.Models;
using DataAnalytics.ViewModels;

namespace DataAnalytics.Services;

public interface IDatasetService
{
    Task<IReadOnlyList<Dataset>> GetDatasetsAsync(string? userId = null);
    Task<Dataset?> GetDatasetAsync(int id);
    Task<Dataset> UploadAsync(IFormFile file, string? userId, CancellationToken cancellationToken = default);
    Task<DatasetPreviewViewModel?> GetPreviewAsync(int id, int take = 100);
    Task DeleteAsync(int id);
}
