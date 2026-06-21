using DataAnalytics.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DataAnalytics.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Users = await _context.Users.CountAsync();
        ViewBag.Datasets = await _context.Datasets.CountAsync();
        ViewBag.Reports = await _context.AnalyticsReports.CountAsync();
        ViewBag.AuditLogs = await _context.AuditLogs.OrderByDescending(x => x.CreatedAtUtc).Take(20).ToListAsync();
        return View();
    }
}
