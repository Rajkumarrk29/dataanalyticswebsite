using DataAnalytics.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DataAnalytics.Controllers;

[Authorize]
public class DatasetsController : Controller
{
    private readonly IDatasetService _datasetService;

    public DatasetsController(IDatasetService datasetService)
    {
        _datasetService = datasetService;
    }

    public async Task<IActionResult> Index()
    {
        var datasets = await _datasetService.GetDatasetsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier));
        return View(datasets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(List<IFormFile> files, CancellationToken cancellationToken)
    {
        if (files.Count == 0)
        {
            TempData["Error"] = "Choose at least one CSV or Excel file.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var file in files.Where(x => x.Length > 0))
        {
            await _datasetService.UploadAsync(file, User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);
        }

        TempData["Success"] = $"{files.Count} dataset(s) uploaded successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _datasetService.GetPreviewAsync(id);
        return model is null ? NotFound() : View(model);
    }

    public async Task<IActionResult> Download(int id)
    {
        var dataset = await _datasetService.GetDatasetAsync(id);
        if (dataset is null)
        {
            return NotFound();
        }

        return Redirect(dataset.StoredFilePath);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _datasetService.DeleteAsync(id);
        TempData["Success"] = "Dataset deleted.";
        return RedirectToAction(nameof(Index));
    }
}
