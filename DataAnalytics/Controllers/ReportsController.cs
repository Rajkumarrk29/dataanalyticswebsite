using DataAnalytics.Models;
using DataAnalytics.Services;
using DataAnalytics.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DataAnalytics.Controllers;

[Authorize]
public class ReportsController : Controller
{
    private readonly IDatasetService _datasetService;
    private readonly IReportService _reportService;

    public ReportsController(IDatasetService datasetService, IReportService reportService)
    {
        _datasetService = datasetService;
        _reportService = reportService;
    }

    public async Task<IActionResult> Index(int? datasetId = null)
    {
        var datasets = await _datasetService.GetDatasetsAsync();
        var model = new ReportCenterViewModel
        {
            Datasets = datasets,
            SelectedDatasetId = datasetId ?? datasets.FirstOrDefault()?.Id,
            ReportHistory = await _reportService.GetHistoryAsync(),
            ScheduledReports = await _reportService.GetSchedulesAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Generate(int datasetId, GeneratedReportType reportType)
    {
        if (datasetId == 0)
        {
            TempData["Error"] = "Upload and select a dataset before generating reports.";
            return RedirectToAction(nameof(Index));
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var report = reportType == GeneratedReportType.FullPackage
            ? await _reportService.GenerateFullPackageAsync(datasetId, userId)
            : await _reportService.GenerateReportAsync(datasetId, reportType, userId);

        TempData[report.Status == ReportStatus.Completed ? "Success" : "Error"] =
            report.Status == ReportStatus.Completed ? $"{report.ReportName} generated." : $"Report failed: {report.Notes}";
        return RedirectToAction(nameof(Index), new { datasetId });
    }

    public async Task<IActionResult> Download(int id)
    {
        var report = await _reportService.GetReportAsync(id);
        if (report is null || report.Status != ReportStatus.Completed)
        {
            return NotFound();
        }

        return Redirect(report.FilePath);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Shared(string token)
    {
        var history = await _reportService.GetHistoryAsync();
        var report = history.FirstOrDefault(x =>
            x.ShareToken == token &&
            x.ShareExpiresAtUtc.HasValue &&
            x.ShareExpiresAtUtc.Value > DateTime.UtcNow);

        return report is null ? NotFound() : Redirect(report.FilePath);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Share(int id)
    {
        var report = await _reportService.CreateShareLinkAsync(id);
        if (report is not null)
        {
            var url = Url.Action(nameof(Shared), "Reports", new { token = report.ShareToken }, Request.Scheme);
            TempData["Success"] = $"Secure report link generated: {url}";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Email(int id, string recipients)
    {
        TempData["Success"] = $"Email queued for report #{id} to {recipients}. Configure SMTP to send externally.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(int datasetId, GeneratedReportType reportType, ReportScheduleFrequency frequency, string recipients)
    {
        await _reportService.ScheduleAsync(datasetId, reportType, frequency, recipients, User.FindFirstValue(ClaimTypes.NameIdentifier));
        TempData["Success"] = $"{frequency} report schedule created.";
        return RedirectToAction(nameof(Index), new { datasetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _reportService.DeleteAsync(id);
        TempData["Success"] = "Report deleted.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Pdf(int id)
    {
        var report = await _reportService.GenerateReportAsync(id, GeneratedReportType.Pdf, User.FindFirstValue(ClaimTypes.NameIdentifier));
        return Redirect(report.FilePath);
    }

    public async Task<IActionResult> Excel(int id)
    {
        return Redirect(await _reportService.GenerateExcelReportAsync(id));
    }
}
