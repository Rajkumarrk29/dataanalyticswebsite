using DataAnalytics.Data;
using DataAnalytics.Models;
using DataAnalytics.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace DataAnalytics.Controllers;

[Authorize]
public class ChatbotController : Controller
{
    private readonly IDatasetService _datasetService;
    private readonly IAnalyticsService _analyticsService;
    private readonly ApplicationDbContext _context;

    public ChatbotController(IDatasetService datasetService, IAnalyticsService analyticsService, ApplicationDbContext context)
    {
        _datasetService = datasetService;
        _analyticsService = analyticsService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Datasets = await _datasetService.GetDatasetsAsync();
        ViewBag.History = await _context.ChatHistory.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(12).ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Ask(int datasetId, string question)
    {
        var result = await _analyticsService.AnswerQuestionAsync(datasetId, question);
        _context.ChatHistory.Add(new ChatHistory
        {
            DatasetId = datasetId,
            Question = question,
            Answer = result["answer"],
            UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        });
        await _context.SaveChangesAsync();
        return Json(result);
    }
}
