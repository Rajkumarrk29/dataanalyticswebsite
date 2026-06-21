using ClosedXML.Excel;
using DataAnalytics.Data;
using DataAnalytics.Models;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using Drawing = DocumentFormat.OpenXml.Drawing;
using Word = DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.IO.Compression;
using System.Text.Json;

namespace DataAnalytics.Services;

public class ReportService : IReportService
{
    private readonly IWebHostEnvironment _environment;
    private readonly IAnalyticsService _analyticsService;
    private readonly IForecastingService _forecastingService;
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ReportService(
        IWebHostEnvironment environment,
        IAnalyticsService analyticsService,
        IForecastingService forecastingService,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _environment = environment;
        _analyticsService = analyticsService;
        _forecastingService = forecastingService;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<GeneratedReport> GenerateReportAsync(int datasetId, GeneratedReportType reportType, string? userId)
    {
        var report = await CreateReportShellAsync(datasetId, reportType, userId);

        try
        {
            report.Status = ReportStatus.Processing;
            await _context.SaveChangesAsync();

            var context = await BuildContextAsync(datasetId);
            var path = reportType switch
            {
                GeneratedReportType.ExecutiveSummary => GenerateExecutiveSummaryPdf(context),
                GeneratedReportType.BoardMeeting => GenerateBoardMeetingPdf(context),
                GeneratedReportType.Word => GenerateWordDocument(context),
                GeneratedReportType.PowerPoint => GeneratePowerPoint(context),
                _ => GenerateFullPdf(context)
            };

            report.FilePath = ToWebPath(path);
            report.ContentType = GetContentType(path);
            report.Status = ReportStatus.Completed;
            report.Notes = context.Narration;
        }
        catch (Exception ex)
        {
            report.Status = ReportStatus.Failed;
            report.Notes = ex.Message;
        }

        await _context.SaveChangesAsync();
        return report;
    }

    public async Task<GeneratedReport> GenerateFullPackageAsync(int datasetId, string? userId)
    {
        var report = await CreateReportShellAsync(datasetId, GeneratedReportType.FullPackage, userId);
        try
        {
            report.Status = ReportStatus.Processing;
            await _context.SaveChangesAsync();

            var context = await BuildContextAsync(datasetId);
            var paths = new[]
            {
                GenerateExecutiveSummaryPdf(context),
                GenerateBoardMeetingPdf(context),
                GenerateFullPdf(context),
                GenerateWordDocument(context),
                GeneratePowerPoint(context),
                GenerateExcelWorkbook(context)
            };

            var zipPath = Path.Combine(GetReportRoot(), $"insightflow-full-package-{datasetId}-{DateTime.UtcNow:yyyyMMddHHmmss}.zip");
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (var path in paths)
                {
                    archive.CreateEntryFromFile(path, Path.GetFileName(path));
                }
            }

            report.FilePath = ToWebPath(zipPath);
            report.ContentType = "application/zip";
            report.Status = ReportStatus.Completed;
            report.Notes = "Full report package generated with PDF, Word, PowerPoint, and Excel outputs.";
        }
        catch (Exception ex)
        {
            report.Status = ReportStatus.Failed;
            report.Notes = ex.Message;
        }

        await _context.SaveChangesAsync();
        return report;
    }

    public async Task<string> GeneratePdfReportAsync(int datasetId)
    {
        var report = await GenerateReportAsync(datasetId, GeneratedReportType.Pdf, null);
        return report.FilePath;
    }

    public async Task<string> GenerateExcelReportAsync(int datasetId)
    {
        var context = await BuildContextAsync(datasetId);
        return ToWebPath(GenerateExcelWorkbook(context));
    }

    public async Task<IReadOnlyList<GeneratedReport>> GetHistoryAsync() =>
        await _context.GeneratedReports
            .AsNoTracking()
            .Include(x => x.Dataset)
            .OrderByDescending(x => x.GeneratedDateUtc)
            .ToListAsync();

    public async Task<IReadOnlyList<ScheduledReport>> GetSchedulesAsync() =>
        await _context.ScheduledReports
            .AsNoTracking()
            .Include(x => x.Dataset)
            .OrderBy(x => x.NextRunAtUtc)
            .ToListAsync();

    public Task<GeneratedReport?> GetReportAsync(int id) =>
        _context.GeneratedReports.Include(x => x.Dataset).FirstOrDefaultAsync(x => x.Id == id);

    public async Task<GeneratedReport?> CreateShareLinkAsync(int id)
    {
        var report = await _context.GeneratedReports.FindAsync(id);
        if (report is null)
        {
            return null;
        }

        report.ShareToken = Guid.NewGuid().ToString("N");
        report.ShareExpiresAtUtc = DateTime.UtcNow.AddDays(14);
        await _context.SaveChangesAsync();
        return report;
    }

    public async Task<ScheduledReport> ScheduleAsync(int datasetId, GeneratedReportType reportType, ReportScheduleFrequency frequency, string recipients, string? userId)
    {
        var schedule = new ScheduledReport
        {
            DatasetId = datasetId,
            ReportType = reportType,
            Frequency = frequency,
            Recipients = recipients,
            CreatedByUserId = userId,
            NextRunAtUtc = CalculateNextRun(frequency)
        };

        _context.ScheduledReports.Add(schedule);
        await _context.SaveChangesAsync();
        return schedule;
    }

    public async Task DeleteAsync(int id)
    {
        var report = await _context.GeneratedReports.FindAsync(id);
        if (report is null)
        {
            return;
        }

        var physicalPath = ToPhysicalPath(report.FilePath);
        if (File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }

        _context.GeneratedReports.Remove(report);
        await _context.SaveChangesAsync();
    }

    private async Task<GeneratedReport> CreateReportShellAsync(int datasetId, GeneratedReportType reportType, string? userId)
    {
        var dataset = await _context.Datasets.FindAsync(datasetId);
        var report = new GeneratedReport
        {
            DatasetId = datasetId,
            ReportType = reportType,
            Status = ReportStatus.Pending,
            ReportName = $"{dataset?.Name ?? "Dataset"} - {FriendlyReportType(reportType)}",
            GeneratedByUserId = userId
        };

        _context.GeneratedReports.Add(report);
        await _context.SaveChangesAsync();
        return report;
    }

    private async Task<ReportBuildContext> BuildContextAsync(int datasetId)
    {
        var dataset = await _context.Datasets
            .Include(x => x.Columns)
            .Include(x => x.Rows)
            .FirstAsync(x => x.Id == datasetId);
        var analytics = await _analyticsService.AnalyzeAsync(datasetId);
        var forecast = await _forecastingService.ForecastAsync(datasetId, "Revenue", "1 Year");
        var recommendations = BuildRecommendations(analytics);
        var risks = BuildRiskAnalysis(analytics);
        var narration = BuildNarration(analytics, recommendations);

        return new ReportBuildContext(dataset, analytics, forecast, recommendations, risks, narration);
    }

    private string GenerateExecutiveSummaryPdf(ReportBuildContext context)
    {
        var path = Path.Combine(GetReportRoot(), $"executive-summary-{context.Dataset.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf");
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Margin(38);
                BuildPdfHeader(page, "Executive Summary Report", context.Dataset.Name);
                page.Content().Column(column =>
                {
                    column.Spacing(14);
                    AddPdfSection(column, "Business Overview", BusinessOverview(context));
                    AddPdfSection(column, "Key Highlights", BuildHighlights(context.Analytics));
                    AddPdfSection(column, "Business Insights", context.Analytics.Insights);
                    AddPdfSection(column, "Recommendations", context.Recommendations);
                    AddPdfSection(column, "Forecast Summary", [$"{context.Forecast.Metric} forecast: {context.Forecast.Summary}", $"Confidence level: {context.Forecast.ConfidenceLevel}%"]);
                    AddPdfSection(column, "AI Report Narration", [context.Narration]);
                });
                BuildPdfFooter(page);
            });
        }).GeneratePdf(path);
        return path;
    }

    private string GenerateBoardMeetingPdf(ReportBuildContext context)
    {
        var path = Path.Combine(GetReportRoot(), $"board-meeting-report-{context.Dataset.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf");
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Margin(36);
                BuildPdfHeader(page, "Board Meeting Report", "CEO, CFO, Directors, Investors, Stakeholders");
                page.Content().Column(column =>
                {
                    column.Spacing(10);
                    AddPdfSection(column, "Executive Overview", [context.Narration]);
                    AddPdfSection(column, "Financial Performance", BusinessOverview(context));
                    AddPdfSection(column, "Revenue Analysis", context.Analytics.RevenueTrend.Select(x => $"{x.Label}: {x.Value:C0}"));
                    AddPdfSection(column, "Department Performance", context.Analytics.DepartmentPerformance.Select(x => $"{x.Label}: {x.Value:C0}"));
                    AddPdfSection(column, "Regional and Product Performance", context.Analytics.CategoryBreakdown.Select(x => $"{x.Label}: {x.Value:C0}"));
                    AddPdfSection(column, "Operational Risks", context.Risks.Select(x => $"{x.Name}: {x.Score} - {x.Description}"));
                    AddPdfSection(column, "Business Opportunities", context.Recommendations);
                    AddPdfSection(column, "Forecast Analysis", [$"{context.Forecast.Summary} Confidence: {context.Forecast.ConfidenceLevel}%"]);
                    AddPdfSection(column, "Strategic Recommendations", context.Recommendations);
                    AddPdfSection(column, "Decision Summary", ["Approve focused investment in top-performing segments.", "Review expense controls for underperforming areas."]);
                    AddPdfSection(column, "Action Items", ["Expand operations in the highest-performing segment.", "Increase marketing investment by 10% where revenue growth is strongest.", "Reduce inventory and operating costs in low-margin categories."]);
                });
                BuildPdfFooter(page);
            });
        }).GeneratePdf(path);
        return path;
    }

    private string GenerateFullPdf(ReportBuildContext context)
    {
        var path = Path.Combine(GetReportRoot(), $"full-report-{context.Dataset.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.pdf");
        Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Margin(36);
                BuildPdfHeader(page, "InsightFlow Full Analytics Report", "Executive Summary, KPIs, Forecasts, Recommendations, Appendix");
                page.Content().Column(column =>
                {
                    column.Spacing(12);
                    AddPdfSection(column, "Table of Contents", ["Business Overview", "KPI Dashboard", "Charts and Tables", "Forecast Results", "AI Recommendations", "Appendix"]);
                    AddPdfSection(column, "Company Information", ["Company: InsightFlow Demo Company", $"Dataset: {context.Dataset.Name}", $"Analysis Date: {DateTime.UtcNow:d}"]);
                    AddPdfSection(column, "KPI Dashboard", BusinessOverview(context));
                    AddPdfSection(column, "Charts", context.Analytics.CategoryBreakdown.Select(x => $"{x.Label}: {x.Value:C0}"));
                    AddPdfSection(column, "Forecast Results", [$"{context.Forecast.Summary} Confidence: {context.Forecast.ConfidenceLevel}%"]);
                    AddPdfSection(column, "AI Recommendations", context.Recommendations);
                    AddPdfSection(column, "Appendix", [$"Rows analyzed: {context.Dataset.TotalRows}", $"Columns analyzed: {context.Dataset.TotalColumns}"]);
                });
                BuildPdfFooter(page);
            });
        }).GeneratePdf(path);
        return path;
    }

    private string GenerateWordDocument(ReportBuildContext context)
    {
        var path = Path.Combine(GetReportRoot(), $"word-report-{context.Dataset.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.docx");
        using var document = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = document.AddMainDocumentPart();
        main.Document = new Word.Document(new Word.Body());
        var body = main.Document.Body!;

        AddWordHeading(body, "InsightFlow Executive Analytics Report", 28);
        AddWordParagraph(body, $"Dataset: {context.Dataset.Name}");
        AddWordParagraph(body, $"Generated: {DateTime.UtcNow:f} UTC");
        AddWordHeading(body, "Executive Summary", 22);
        AddWordParagraph(body, context.Narration);
        AddWordHeading(body, "Detailed Analysis", 22);
        foreach (var line in BusinessOverview(context))
        {
            AddWordParagraph(body, line);
        }
        AddWordHeading(body, "Forecasts", 22);
        AddWordParagraph(body, $"{context.Forecast.Summary} Confidence: {context.Forecast.ConfidenceLevel}%");
        AddWordHeading(body, "Recommendations", 22);
        foreach (var recommendation in context.Recommendations)
        {
            AddWordParagraph(body, recommendation);
        }
        AddWordHeading(body, "Data Tables", 22);
        foreach (var item in context.Analytics.CategoryBreakdown)
        {
            AddWordParagraph(body, $"{item.Label}: {item.Value:C0}");
        }

        main.Document.Save();
        return path;
    }

    private string GeneratePowerPoint(ReportBuildContext context)
    {
        var path = Path.Combine(GetReportRoot(), $"board-presentation-{context.Dataset.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.pptx");
        using var presentation = PresentationDocument.Create(path, PresentationDocumentType.Presentation);
        var presentationPart = presentation.AddPresentationPart();
        presentationPart.Presentation = new Presentation();
        var slideIdList = presentationPart.Presentation.AppendChild(new SlideIdList());

        var slides = new[]
        {
            ("InsightFlow Board Presentation", context.Dataset.Name),
            ("Business Overview", string.Join("\n", BusinessOverview(context))),
            ("Key KPIs", KpiText(context)),
            ("Revenue Analysis", string.Join("\n", context.Analytics.RevenueTrend.Take(6).Select(x => $"{x.Label}: {x.Value:C0}"))),
            ("Profit Analysis", $"Profit margin: {context.Analytics.Kpis.GetValueOrDefault("ProfitMargin"):N1}%"),
            ("Regional Performance", string.Join("\n", context.Analytics.CategoryBreakdown.Take(5).Select(x => $"{x.Label}: {x.Value:C0}"))),
            ("Product Performance", string.Join("\n", context.Analytics.DepartmentPerformance.Take(5).Select(x => $"{x.Label}: {x.Value:C0}"))),
            ("Forecast Results", $"{context.Forecast.Summary}\nConfidence: {context.Forecast.ConfidenceLevel}%"),
            ("AI Insights", string.Join("\n", context.Analytics.Insights.Take(4))),
            ("Recommendations", string.Join("\n", context.Recommendations.Take(5))),
            ("Risks", string.Join("\n", context.Risks.Select(x => $"{x.Name}: {x.Score}"))),
            ("Conclusion", context.Narration)
        };

        for (var index = 0; index < slides.Length; index++)
        {
            var slidePart = presentationPart.AddNewPart<SlidePart>();
            slidePart.Slide = CreateSlide(slides[index].Item1, slides[index].Item2);
            slidePart.Slide.Save();
            slideIdList.Append(new SlideId
            {
                Id = (UInt32Value)(uint)(256 + index),
                RelationshipId = presentationPart.GetIdOfPart(slidePart)
            });
        }

        presentationPart.Presentation.Save();
        return path;
    }

    private string GenerateExcelWorkbook(ReportBuildContext context)
    {
        var path = Path.Combine(GetReportRoot(), $"analytics-workbook-{context.Dataset.Id}-{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
        using var workbook = new XLWorkbook();
        var kpi = workbook.AddWorksheet("KPIs");
        kpi.Cell(1, 1).Value = "Metric";
        kpi.Cell(1, 2).Value = "Value";
        var row = 2;
        foreach (var item in context.Analytics.Kpis)
        {
            kpi.Cell(row, 1).Value = item.Key;
            kpi.Cell(row, 2).Value = item.Value;
            row++;
        }

        var insights = workbook.AddWorksheet("Insights");
        for (var i = 0; i < context.Analytics.Insights.Count; i++)
        {
            insights.Cell(i + 1, 1).Value = context.Analytics.Insights[i];
        }

        var forecast = workbook.AddWorksheet("Forecast");
        forecast.Cell(1, 1).Value = context.Forecast.Summary;
        forecast.Cell(2, 1).Value = context.Forecast.ForecastJson;
        workbook.SaveAs(path);
        return path;
    }

    private static Slide CreateSlide(string title, string body)
    {
        return new Slide(
            new CommonSlideData(
                new ShapeTree(
                    new NonVisualGroupShapeProperties(
                        new NonVisualDrawingProperties { Id = 1U, Name = string.Empty },
                        new NonVisualGroupShapeDrawingProperties(),
                        new ApplicationNonVisualDrawingProperties()),
                    new GroupShapeProperties(new Drawing.TransformGroup()),
                    CreateTextShape(2U, "Title", title, 600000, 450000, 8200000, 700000, 3200),
                    CreateTextShape(3U, "Body", body, 700000, 1400000, 8000000, 4800000, 1800))),
            new ColorMapOverride(new Drawing.MasterColorMapping()));
    }

    private static Shape CreateTextShape(uint id, string name, string text, long x, long y, long cx, long cy, int fontSize)
    {
        var paragraphs = text.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => new Drawing.Paragraph(new Drawing.Run(
                new Drawing.RunProperties { FontSize = fontSize },
                new Drawing.Text(line))))
            .ToList();

        var textBody = new TextBody(new Drawing.BodyProperties(), new Drawing.ListStyle());
        foreach (var paragraph in paragraphs.DefaultIfEmpty(new Drawing.Paragraph(new Drawing.Run(new Drawing.Text(string.Empty)))))
        {
            textBody.Append(paragraph);
        }

        return new Shape(
            new NonVisualShapeProperties(
                new NonVisualDrawingProperties { Id = id, Name = name },
                new NonVisualShapeDrawingProperties(new Drawing.ShapeLocks { NoGrouping = true }),
                new ApplicationNonVisualDrawingProperties()),
            new ShapeProperties(
                new Drawing.Transform2D(
                    new Drawing.Offset { X = x, Y = y },
                    new Drawing.Extents { Cx = cx, Cy = cy })),
            textBody);
    }

    private static void AddWordHeading(Word.Body body, string text, int size)
    {
        body.AppendChild(new Word.Paragraph(new Word.Run(new Word.RunProperties(new Word.Bold(), new Word.FontSize { Val = size.ToString() }), new Word.Text(text))));
    }

    private static void AddWordParagraph(Word.Body body, string text)
    {
        body.AppendChild(new Word.Paragraph(new Word.Run(new Word.Text(text))));
    }

    private static void BuildPdfHeader(PageDescriptor page, string title, string subtitle)
    {
        page.Header().Column(column =>
        {
            column.Item().Text("InsightFlow AI").FontSize(12).FontColor(Colors.Blue.Darken2).SemiBold();
            column.Item().Text(title).FontSize(22).SemiBold();
            column.Item().Text(subtitle).FontSize(10).FontColor(Colors.Grey.Darken2);
            column.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
        });
    }

    private static void BuildPdfFooter(PageDescriptor page)
    {
        page.Footer().AlignRight().Text(text =>
        {
            text.Span("Page ");
            text.CurrentPageNumber();
            text.Span(" of ");
            text.TotalPages();
        });
    }

    private static void AddPdfSection(ColumnDescriptor column, string title, IEnumerable<string> lines)
    {
        column.Item().Text(title).FontSize(14).SemiBold().FontColor(Colors.Blue.Darken3);
        foreach (var line in lines.DefaultIfEmpty("No data available."))
        {
            column.Item().Text($"• {line}").FontSize(10);
        }
    }

    private static IReadOnlyList<string> BusinessOverview(ReportBuildContext context) =>
    [
        $"Dataset Name: {context.Dataset.Name}",
        $"Analysis Date: {DateTime.UtcNow:d}",
        $"Reporting Period: Uploaded on {context.Dataset.UploadDateUtc:d}",
        $"Total Revenue: {context.Analytics.Kpis.GetValueOrDefault("TotalRevenue"):C0}",
        $"Total Profit: {context.Analytics.Kpis.GetValueOrDefault("TotalProfit"):C0}",
        $"Total Expenses: {context.Analytics.Kpis.GetValueOrDefault("TotalExpenses"):C0}",
        $"Growth Percentage: {context.Analytics.Kpis.GetValueOrDefault("GrowthPercentage"):N1}%"
    ];

    private static IReadOnlyList<string> BuildHighlights(AnalyticsResult analytics)
    {
        var highlights = new List<string>
        {
            $"Revenue changed by {analytics.Kpis.GetValueOrDefault("GrowthPercentage"):N1}%.",
            $"Profit margin is {analytics.Kpis.GetValueOrDefault("ProfitMargin"):N1}%."
        };
        if (analytics.CategoryBreakdown.FirstOrDefault() is { } topSegment)
        {
            highlights.Add($"{topSegment.Label} generated the highest measured performance.");
        }

        if (analytics.DepartmentPerformance.FirstOrDefault() is { } topDepartment)
        {
            highlights.Add($"{topDepartment.Label} is the leading department or segment.");
        }

        return highlights;
    }

    private static IReadOnlyList<string> BuildRecommendations(AnalyticsResult analytics)
    {
        var recommendations = new List<string>
        {
            "Increase focus on top-selling products and strongest customer segments.",
            "Reduce spending in underperforming regions or departments after margin review.",
            "Improve inventory planning around seasonal demand patterns.",
            "Increase customer retention efforts for high-value accounts."
        };

        if (analytics.Kpis.GetValueOrDefault("ProfitMargin") < 20)
        {
            recommendations.Insert(0, "Launch an operational cost review because profit margin is below the preferred executive threshold.");
        }

        return recommendations;
    }

    private static IReadOnlyList<RiskFinding> BuildRiskAnalysis(AnalyticsResult analytics)
    {
        var growth = analytics.Kpis.GetValueOrDefault("GrowthPercentage");
        var margin = analytics.Kpis.GetValueOrDefault("ProfitMargin");
        var expenses = analytics.Kpis.GetValueOrDefault("TotalExpenses");
        var revenue = analytics.Kpis.GetValueOrDefault("TotalRevenue");

        return
        [
            new RiskFinding("Revenue Decline", growth < 0 ? "High" : growth < 5 ? "Medium" : "Low", "Tracks whether revenue is declining or growing below target."),
            new RiskFinding("Profit Pressure", margin < 10 ? "High" : margin < 20 ? "Medium" : "Low", "Evaluates margin resilience and profitability quality."),
            new RiskFinding("Expense Spike", revenue > 0 && expenses / revenue > .75m ? "High" : expenses > 0 ? "Medium" : "Low", "Flags elevated expense ratios against revenue."),
            new RiskFinding("Seasonal Drops", analytics.RevenueTrend.Count >= 4 && analytics.RevenueTrend.Last().Value < analytics.RevenueTrend.First().Value ? "Medium" : "Low", "Looks for late-period performance softening."),
            new RiskFinding("Low-Performing Products", analytics.CategoryBreakdown.Count > 5 ? "Medium" : "Low", "Highlights portfolio concentration and tail performance.")
        ];
    }

    private static string BuildNarration(AnalyticsResult analytics, IReadOnlyList<string> recommendations)
    {
        var growth = analytics.Kpis.GetValueOrDefault("GrowthPercentage");
        var margin = analytics.Kpis.GetValueOrDefault("ProfitMargin");
        var top = analytics.CategoryBreakdown.FirstOrDefault()?.Label ?? "the strongest segment";
        return $"The company achieved {(growth >= 0 ? "positive" : "challenging")} momentum during the reporting period. Revenue changed by {growth:N1}%, driven primarily by performance in {top}. Profit margin stands at {margin:N1}%, giving leadership a clear view of operating efficiency. Forecast analysis indicates the current trend can support planning discussions, while strategic focus on top-performing segments and disciplined expense management is recommended.";
    }

    private static string KpiText(ReportBuildContext context) =>
        string.Join("\n", context.Analytics.Kpis.Select(x => $"{x.Key}: {x.Value:N2}"));

    private string GetReportRoot()
    {
        var reportRoot = Path.Combine(_environment.WebRootPath, "reports");
        Directory.CreateDirectory(reportRoot);
        return reportRoot;
    }

    private string ToWebPath(string physicalPath) => $"/reports/{Path.GetFileName(physicalPath)}";

    private string ToPhysicalPath(string webPath) => Path.Combine(GetReportRoot(), Path.GetFileName(webPath));

    private static string FriendlyReportType(GeneratedReportType reportType) =>
        reportType.ToString().Replace("PowerPoint", "PowerPoint Presentation").Replace("Pdf", "PDF Report");

    private static DateTime CalculateNextRun(ReportScheduleFrequency frequency) =>
        frequency switch
        {
            ReportScheduleFrequency.Daily => DateTime.UtcNow.AddDays(1),
            ReportScheduleFrequency.Weekly => DateTime.UtcNow.AddDays(7),
            ReportScheduleFrequency.Quarterly => DateTime.UtcNow.AddMonths(3),
            _ => DateTime.UtcNow.AddMonths(1)
        };

    private static string GetContentType(string path) =>
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".zip" => "application/zip",
            _ => "application/octet-stream"
        };
}

public record RiskFinding(string Name, string Score, string Description);

public record ReportBuildContext(
    Dataset Dataset,
    AnalyticsResult Analytics,
    ForecastResult Forecast,
    IReadOnlyList<string> Recommendations,
    IReadOnlyList<RiskFinding> Risks,
    string Narration);
