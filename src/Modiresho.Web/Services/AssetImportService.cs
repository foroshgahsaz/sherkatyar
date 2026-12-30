using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class AssetImportService(ModireshoDbContext db, AssetDomainService assets)
{
    public async Task<(int Imported, int Skipped, string Message)> ImportAsync(Stream stream, string fileName, CancellationToken ct = default)
    {
        // BrowserFileStream only allows async reads; buffer once then parse.
        await using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var rows = ext switch
        {
            ".xlsx" or ".xlsm" => ReadExcel(buffer),
            ".csv" or ".txt" => await ReadCsvAsync(buffer, ct),
            _ => throw new InvalidOperationException("فرمت مجاز: xlsx یا csv"),
        };

        return await ImportLinesCoreAsync(rows, ct);
    }

    public Task<(int Imported, int Skipped, string Message)> ImportLinesAsync(IEnumerable<AssetImportLine> lines, CancellationToken ct = default) =>
        ImportLinesCoreAsync(lines.ToList(), ct);

    private async Task<(int Imported, int Skipped, string Message)> ImportLinesCoreAsync(
        List<AssetImportLine> lines,
        CancellationToken ct)
    {
        if (lines.Count == 0)
        {
            return (0, 0, "فایل خالی است.");
        }

        var categoryLookup = await BuildCategoryLookupAsync(ct);
        var units = await db.OrganizationalUnits.AsNoTracking().ToListAsync(ct);
        var employees = await db.Employees.AsNoTracking().ToListAsync(ct);

        var imported = 0;
        var skipped = 0;

        foreach (var row in lines)
        {
            if (string.IsNullOrWhiteSpace(row.Name))
            {
                skipped++;
                continue;
            }

            var qty = row.Quantity < 1 ? 1 : row.Quantity;
            var unitId = row.OrganizationalUnitId ?? ResolveUnitId(row.LocationOrUnit, row.UnitCode, units);
            var assigneeId = row.AssigneeEmployeeId ?? ResolveEmployeeId(row.AssigneeName, employees);
            var locationText = row.LocationOrUnit?.Trim();

            int? categoryId = row.CategoryId;
            if (categoryId is null && !string.IsNullOrWhiteSpace(row.CategoryCode)
                && categoryLookup.TryGetValue(row.CategoryCode.Trim(), out var catId))
            {
                categoryId = catId;
            }

            decimal? price = null;
            if (!string.IsNullOrWhiteSpace(row.PurchasePrice)
                && decimal.TryParse(PersianDateFormatting.ToWesternDigits(row.PurchasePrice).Replace(",", ""), out var p))
            {
                price = p;
            }

            for (var seq = 1; seq <= qty; seq++)
            {
                var code = BuildAssetCode(row, seq, qty);
                if (await db.Assets.AnyAsync(a => a.AssetCode == code, ct))
                {
                    skipped++;
                    continue;
                }

                var item = new AssetItem
                {
                    AssetCode = code,
                    Name = row.Name.Trim(),
                    CategoryId = categoryId,
                    OrganizationalUnitId = unitId,
                    Location = locationText,
                    BrandModel = row.BrandModel?.Trim(),
                    SerialNumber = row.SerialNumber?.Trim(),
                    PurchaseDateShamsi = row.PurchaseDateShamsi,
                    PurchasePrice = price,
                    Supplier = row.Supplier,
                    InvoiceNumber = row.InvoiceNumber,
                    AssignedEmployeeId = assigneeId,
                    Notes = row.Notes,
                };
                item.BookValue = assets.CalculateBookValue(item);
                db.Assets.Add(item);
                imported++;
            }
        }

        await db.SaveChangesAsync(ct);
        return (imported, skipped, $"ورود انجام شد: {imported} قلم اموال ثبت شد، {skipped} ردیف/قلم رد شد.");
    }

    private static string BuildAssetCode(AssetImportLine row, int sequence, int quantity)
    {
        if (!string.IsNullOrWhiteSpace(row.AssetCode))
        {
            var baseCode = row.AssetCode.Trim();
            return quantity > 1 ? $"{baseCode}-{sequence:D2}" : baseCode;
        }

        var rowPart = string.IsNullOrWhiteSpace(row.RowIndex)
            ? null
            : PersianDateFormatting.ToWesternDigits(row.RowIndex.Trim());
        if (string.IsNullOrWhiteSpace(rowPart))
        {
            rowPart = DateTime.UtcNow.ToString("HHmmss", CultureInfo.InvariantCulture);
        }

        return quantity > 1 ? $"AM-{rowPart}-{sequence:D2}" : $"AM-{rowPart}";
    }

    private static int? ResolveUnitId(string? locationOrUnit, string? unitCode, List<OrganizationalUnit> units)
    {
        if (!string.IsNullOrWhiteSpace(unitCode))
        {
            var byCode = units.FirstOrDefault(u => string.Equals(u.Code, unitCode.Trim(), StringComparison.OrdinalIgnoreCase));
            if (byCode is not null)
            {
                return byCode.Id;
            }
        }

        if (string.IsNullOrWhiteSpace(locationOrUnit))
        {
            return null;
        }

        var text = locationOrUnit.Trim();
        var exact = units.FirstOrDefault(u => string.Equals(u.Name, text, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact.Id;
        }

        return units.FirstOrDefault(u => text.Contains(u.Name, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    private static int? ResolveEmployeeId(string? assigneeName, List<Employee> employees)
    {
        if (string.IsNullOrWhiteSpace(assigneeName))
        {
            return null;
        }

        var name = assigneeName.Trim()
            .Replace("آقای", "", StringComparison.OrdinalIgnoreCase)
            .Replace("آقا", "", StringComparison.OrdinalIgnoreCase)
            .Replace("خانم", "", StringComparison.OrdinalIgnoreCase)
            .Trim();

        var exact = employees.FirstOrDefault(e => string.Equals(e.FullName, name, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact.Id;
        }

        exact = employees.FirstOrDefault(e => string.Equals(e.FullName, assigneeName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact.Id;
        }

        return employees.FirstOrDefault(e =>
                e.FullName.Contains(name, StringComparison.OrdinalIgnoreCase)
                || name.Contains(e.FullName, StringComparison.OrdinalIgnoreCase))
            ?.Id;
    }

    private async Task<Dictionary<string, int>> BuildCategoryLookupAsync(CancellationToken ct)
    {
        var categoryLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in await db.AssetCategories.AsNoTracking().ToListAsync(ct))
        {
            if (!string.IsNullOrWhiteSpace(category.Code))
            {
                categoryLookup.TryAdd(category.Code.Trim(), category.Id);
            }

            categoryLookup.TryAdd(category.Name.Trim(), category.Id);
        }

        return categoryLookup;
    }

    private static List<AssetImportLine> ReadExcel(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();
        var headerRow = sheet.FirstRowUsed();
        var headers = headerRow.CellsUsed().ToDictionary(c => NormalizeHeader(c.GetString()), c => c.Address.ColumnNumber);
        var list = new List<AssetImportLine>();
        foreach (var row in sheet.RowsUsed().Skip(1))
        {
            var line = new AssetImportLine
            {
                RowIndex = Cell(row, headers, "ردیف", "radif", "row", "no"),
                AssetCode = Cell(row, headers, "کداموال", "assetcode", "کد", "code"),
                Name = Cell(row, headers, "ناماموال", "نام", "name", "title"),
                BrandModel = Cell(row, headers, "برندمدل", "برند", "brandmodel", "model"),
                LocationOrUnit = Cell(row, headers, "محلاستقرارواحد", "محلاستقرار", "واحد", "location", "unit"),
                AssigneeName = Cell(row, headers, "مسئولتحویلگیرنده", "مسئولتحویل", "مسئول", "assignee", "تحویلگیرنده"),
                CategoryCode = Cell(row, headers, "گروه", "categorycode"),
                PurchasePrice = Cell(row, headers, "قیمت", "purchaseprice"),
                PurchaseDateShamsi = Cell(row, headers, "تاریخخرید", "purchasedate", "تاریخ"),
                SerialNumber = Cell(row, headers, "سریال", "serial"),
                UnitCode = Cell(row, headers, "کدواحد", "unitcode"),
                Supplier = Cell(row, headers, "تأمین", "supplier"),
                InvoiceNumber = Cell(row, headers, "فاکتور", "invoice"),
                Notes = Cell(row, headers, "توضیح", "notes"),
            };

            var qtyText = Cell(row, headers, "تعداد", "quantity", "count", "qty");
            line.Quantity = ParseQuantity(qtyText);

            if (!string.IsNullOrWhiteSpace(line.Name)
                || !string.IsNullOrWhiteSpace(line.AssetCode)
                || !string.IsNullOrWhiteSpace(line.RowIndex))
            {
                list.Add(line);
            }
        }

        return list;
    }

    private static async Task<List<AssetImportLine>> ReadCsvAsync(Stream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var headerLine = await reader.ReadLineAsync(ct);
        if (headerLine is null)
        {
            return [];
        }

        var headers = headerLine.Split(',').Select(NormalizeHeader).ToArray();
        var list = new List<AssetImportLine>();
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var cells = line.Split(',');
            var importLine = new AssetImportLine
            {
                RowIndex = Get(cells, headers, "ردیف", "radif", "row"),
                AssetCode = Get(cells, headers, "کداموال", "assetcode", "کد"),
                Name = Get(cells, headers, "ناماموال", "نام", "name"),
                BrandModel = Get(cells, headers, "برندمدل", "brandmodel", "مدل"),
                LocationOrUnit = Get(cells, headers, "محلاستقرارواحد", "محل", "location"),
                AssigneeName = Get(cells, headers, "مسئولتحویلگیرنده", "مسئول", "assignee"),
                CategoryCode = Get(cells, headers, "categorycode", "گروه"),
                PurchasePrice = Get(cells, headers, "purchaseprice", "قیمت"),
                PurchaseDateShamsi = Get(cells, headers, "purchasedate", "تاریخ"),
                SerialNumber = Get(cells, headers, "serial", "سریال"),
                UnitCode = Get(cells, headers, "unitcode"),
            };
            importLine.Quantity = ParseQuantity(Get(cells, headers, "تعداد", "quantity", "qty"));
            list.Add(importLine);
        }

        return list;
    }

    private static int ParseQuantity(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 1;
        }

        var normalized = PersianDateFormatting.ToWesternDigits(text.Trim());
        return int.TryParse(normalized, out var qty) && qty > 0 ? qty : 1;
    }

    private static string? Cell(IXLRow row, Dictionary<string, int> headers, params string[] keys)
    {
        foreach (var key in keys)
        {
            var normalized = NormalizeHeader(key);
            if (headers.TryGetValue(normalized, out var col))
            {
                return ReadCellText(row.Cell(col));
            }
        }

        return null;
    }

    private static string? Get(string[] cells, string[] headers, params string[] keys)
    {
        foreach (var key in keys)
        {
            var normalized = NormalizeHeader(key);
            var index = Array.FindIndex(headers, h => h == normalized);
            if (index >= 0 && index < cells.Length)
            {
                return cells[index].Trim();
            }
        }

        return null;
    }

    private static string? ReadCellText(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        if (cell.DataType == XLDataType.Number)
        {
            var n = cell.GetDouble();
            return n.ToString("0.##", CultureInfo.InvariantCulture);
        }

        var text = cell.GetString().Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static string NormalizeHeader(string? value)
    {
        var s = PersianDateFormatting.ToWesternDigits(value?.Trim() ?? "");
        s = s.Replace(" ", "", StringComparison.Ordinal)
            .Replace("/", "", StringComparison.Ordinal)
            .Replace("\\", "", StringComparison.Ordinal)
            .Replace("‌", "", StringComparison.Ordinal)
            .Replace("_", "", StringComparison.Ordinal);
        return s.ToLowerInvariant();
    }
}