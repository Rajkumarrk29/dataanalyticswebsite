using DataAnalytics.Data;
using DataAnalytics.Models;
using DataAnalytics.ViewModels;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using System.Globalization;
using System.Text.Json;

namespace DataAnalytics.Services;

public class DatasetService : IDatasetService
{
    private static readonly string[] AllowedExtensions = [".csv", ".xlsx"];
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;

    public DatasetService(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
    }

    public async Task<IReadOnlyList<Dataset>> GetDatasetsAsync(string? userId = null)
    {
        var query = _context.Datasets.AsNoTracking().OrderByDescending(x => x.UploadDateUtc).AsQueryable();
        if (!string.IsNullOrWhiteSpace(userId))
        {
            query = query.Where(x => x.OwnerId == userId);
        }

        return await query.ToListAsync();
    }

    public Task<Dataset?> GetDatasetAsync(int id) =>
        _context.Datasets.Include(x => x.Columns).Include(x => x.Rows.OrderBy(r => r.RowNumber).Take(250)).FirstOrDefaultAsync(x => x.Id == id);

    public async Task<Dataset> UploadAsync(IFormFile file, string? userId, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Only .csv and .xlsx files are supported.");
        }

        var uploadRoot = Path.Combine(_environment.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadRoot);
        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var storedPath = Path.Combine(uploadRoot, storedFileName);

        await using (var stream = File.Create(storedPath))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var parsedRows = extension == ".csv"
            ? await ParseCsvAsync(storedPath, cancellationToken)
            : await ParseExcelAsync(storedPath, cancellationToken);

        if (parsedRows.Count == 0)
        {
            throw new InvalidOperationException("The file did not contain any readable rows.");
        }

        var headers = parsedRows.First().Keys.ToList();
        var dataset = new Dataset
        {
            Name = Path.GetFileNameWithoutExtension(file.FileName),
            OriginalFileName = file.FileName,
            StoredFilePath = $"/uploads/{storedFileName}",
            ContentType = file.ContentType,
            OwnerId = userId,
            TotalRows = parsedRows.Count,
            TotalColumns = headers.Count,
            Status = DatasetStatus.Uploaded
        };

        foreach (var header in headers.Select((name, index) => new { name, index }))
        {
            var values = parsedRows.Select(x => x.TryGetValue(header.name, out var value) ? value : string.Empty).ToList();
            dataset.Columns.Add(new DatasetColumn
            {
                Name = header.name,
                Ordinal = header.index,
                DataType = DetectDataType(values),
                IsNumeric = values.Any(IsDecimal),
                IsDate = values.Any(IsDate)
            });
        }

        foreach (var row in parsedRows.Select((value, index) => new { value, index }))
        {
            dataset.Rows.Add(new DatasetRow
            {
                RowNumber = row.index + 1,
                RawJson = JsonSerializer.Serialize(row.value)
            });
        }

        _context.Datasets.Add(dataset);
        _context.AuditLogs.Add(new AuditLog { EventType = "Dataset.Uploaded", EntityName = nameof(Dataset), Details = file.FileName, UserId = userId });
        await _context.SaveChangesAsync(cancellationToken);

        return dataset;
    }

    public async Task<DatasetPreviewViewModel?> GetPreviewAsync(int id, int take = 100)
    {
        var dataset = await _context.Datasets
            .AsNoTracking()
            .Include(x => x.Columns.OrderBy(c => c.Ordinal))
            .Include(x => x.Rows.OrderBy(r => r.RowNumber).Take(take))
            .FirstOrDefaultAsync(x => x.Id == id);

        if (dataset is null)
        {
            return null;
        }

        return new DatasetPreviewViewModel
        {
            Dataset = dataset,
            Columns = dataset.Columns.OrderBy(x => x.Ordinal).Select(x => x.Name).ToList(),
            Rows = dataset.Rows.OrderBy(x => x.RowNumber)
                .Select(x => JsonSerializer.Deserialize<Dictionary<string, string>>(x.RawJson) ?? [])
                .ToList()
        };
    }

    public async Task DeleteAsync(int id)
    {
        var dataset = await _context.Datasets.FindAsync(id);
        if (dataset is null)
        {
            return;
        }

        _context.Datasets.Remove(dataset);
        await _context.SaveChangesAsync();
    }

    private static async Task<List<Dictionary<string, string>>> ParseCsvAsync(string path, CancellationToken cancellationToken)
    {
        var lines = await File.ReadAllLinesAsync(path, cancellationToken);
        if (lines.Length < 2)
        {
            return [];
        }

        var headers = SplitCsvLine(lines[0]);
        return lines.Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line =>
            {
                var cells = SplitCsvLine(line);
                return headers.Select((header, index) => new { header, value = index < cells.Count ? cells[index] : string.Empty })
                    .ToDictionary(x => x.header, x => x.value);
            })
            .ToList();
    }

    private static async Task<List<Dictionary<string, string>>> ParseExcelAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        using var package = new ExcelPackage(stream);
        var rows = new List<Dictionary<string, string>>();

        foreach (var worksheet in package.Workbook.Worksheets.Where(x => x.Dimension is not null))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var headers = Enumerable.Range(1, worksheet.Dimension.End.Column)
                .Select(col => worksheet.Cells[1, col].Text.Trim())
                .Select((header, index) => string.IsNullOrWhiteSpace(header) ? $"Column {index + 1}" : header)
                .ToList();

            for (var row = 2; row <= worksheet.Dimension.End.Row; row++)
            {
                var item = new Dictionary<string, string>();
                for (var col = 1; col <= headers.Count; col++)
                {
                    item[headers[col - 1]] = worksheet.Cells[row, col].Text;
                }

                if (item.Values.Any(x => !string.IsNullOrWhiteSpace(x)))
                {
                    rows.Add(item);
                }
            }
        }

        return rows;
    }

    private static List<string> SplitCsvLine(string line)
    {
        var values = new List<string>();
        var current = string.Empty;
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (ch == ',' && !inQuotes)
            {
                values.Add(current.Trim());
                current = string.Empty;
                continue;
            }

            current += ch;
        }

        values.Add(current.Trim());
        return values;
    }

    private static string DetectDataType(IEnumerable<string> values)
    {
        var sample = values.Where(x => !string.IsNullOrWhiteSpace(x)).Take(50).ToList();
        if (sample.Count == 0)
        {
            return "Text";
        }

        if (sample.All(IsDecimal))
        {
            return "Number";
        }

        if (sample.All(IsDate))
        {
            return "Date";
        }

        return "Text";
    }

    private static bool IsDecimal(string value) =>
        decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out _)
        || decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out _);

    private static bool IsDate(string value) => DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.AssumeLocal, out _);
}
