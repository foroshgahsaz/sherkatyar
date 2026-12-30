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
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var rows = ext switch
        {
            ".xlsx" or ".xlsm" => ReadExcel(stream),
            ".csv" or ".txt" => await ReadCsvAsync(stream, ct),
            _ => throw new InvalidOperationException("فرمت مجاز: xlsx یا csv"),
        };

        if (rows.Count == 0)
        {
            return (0, 0, "فایل خالی است.");
        }

        var categoryLookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var category in await db.AssetCategories.AsNoTracking().ToListAsync(ct))
        {
            if (!string.IsNullOrWhiteSpace(category.Code))
            {
                categoryLookup.TryAdd(category.Code.Trim(), category.Id);
            }

            categoryLookup.TryAdd(category.Name.Trim(), category.Id);
        }
        var units = await db.OrganizationalUnits.AsNoTracking().ToListAsync(ct);
        var imported = 0;
        var skipped = 0;

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.AssetCode) || string.IsNullOrWhiteSpace(row.Name))
            {
                skipped++;
                continue;
            }

            var code = row.AssetCode.Trim();
            if (await db.Assets.AnyAsync(a => a.AssetCode == code, ct))
            {
                skipped++;
                continue;
            }

            int? categoryId = null;
            if (!string.IsNullOrWhiteSpace(row.CategoryCode) && categoryLookup.TryGetValue(row.CategoryCode.Trim(), out var catId))
            {
                categoryId = catId;
            }

            int? unitId = null;
            if (!string.IsNullOrWhiteSpace(row.UnitCode))
            {
                unitId = units.FirstOrDefault(u => string.Equals(u.Code, row.UnitCode, StringComparison.OrdinalIgnoreCase))?.Id;
            }

            decimal? price = null;
            if (!string.IsNullOrWhiteSpace(row.PurchasePrice) && decimal.TryParse(row.PurchasePrice.Replace(",", ""), out var p))
            {
                price = p;
            }

            var item = new AssetItem
            {
                AssetCode = code,
                Name = row.Name.Trim(),
                CategoryId = categoryId,
                OrganizationalUnitId = unitId,
                Location = row.Location,
                BrandModel = row.BrandModel,
                SerialNumber = row.SerialNumber,
                PurchaseDateShamsi = row.PurchaseDateShamsi,
                PurchasePrice = price,
                Supplier = row.Supplier,
                InvoiceNumber = row.InvoiceNumber,
                Notes = row.Notes,
            };
            item.BookValue = assets.CalculateBookValue(item);
            db.Assets.Add(item);
            imported++;
        }

        await db.SaveChangesAsync(ct);
        return (imported, skipped, $"ورود انجام شد: {imported} ثبت جدید، {skipped} ردیف رد شد.");
    }

    private static List<AssetImportRow> ReadExcel(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.First();
        var headerRow = sheet.FirstRowUsed();
        var headers = headerRow.CellsUsed().ToDictionary(c => NormalizeHeader(c.GetString()), c => c.Address.ColumnNumber);
        var list = new List<AssetImportRow>();
        foreach (var row in sheet.RowsUsed().Skip(1))
        {
            list.Add(new AssetImportRow
            {
                AssetCode = Cell(row, headers, "assetcode", "کد"),
                Name = Cell(row, headers, "name", "نام"),
                CategoryCode = Cell(row, headers, "categorycode", "گروه"),
                PurchasePrice = Cell(row, headers, "purchaseprice", "قیمت"),
                PurchaseDateShamsi = Cell(row, headers, "purchasedate", "تاریخ"),
                Location = Cell(row, headers, "location", "محل"),
                BrandModel = Cell(row, headers, "brandmodel", "مدل"),
                SerialNumber = Cell(row, headers, "serial", "سریال"),
                UnitCode = Cell(row, headers, "unitcode", "واحد"),
                Supplier = Cell(row, headers, "supplier", "تأمین"),
                InvoiceNumber = Cell(row, headers, "invoice", "فاکتور"),
                Notes = Cell(row, headers, "notes", "توضیح"),
            });
        }

        return list;
    }

    private static string? Cell(IXLRow row, Dictionary<string, int> headers, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (headers.TryGetValue(key, out var col))
            {
                return row.Cell(col).GetString().Trim();
            }
        }

        return null;
    }

    private static async Task<List<AssetImportRow>> ReadCsvAsync(Stream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var headerLine = await reader.ReadLineAsync(ct);
        if (headerLine is null)
        {
            return [];
        }

        var headers = headerLine.Split(',').Select(NormalizeHeader).ToArray();
        var list = new List<AssetImportRow>();
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var cells = line.Split(',');
            list.Add(new AssetImportRow
            {
                AssetCode = Get(cells, headers, "assetcode", "کد"),
                Name = Get(cells, headers, "name", "نام"),
                CategoryCode = Get(cells, headers, "categorycode", "گروه"),
                PurchasePrice = Get(cells, headers, "purchaseprice", "قیمت"),
                PurchaseDateShamsi = Get(cells, headers, "purchasedate", "تاریخ"),
                Location = Get(cells, headers, "location", "محل"),
                BrandModel = Get(cells, headers, "brandmodel", "مدل"),
                SerialNumber = Get(cells, headers, "serial", "سریال"),
                UnitCode = Get(cells, headers, "unitcode", "واحد"),
            });
        }

        return list;
    }

    private static string? Get(string[] cells, string[] headers, params string[] keys)
    {
        foreach (var key in keys)
        {
            var index = Array.FindIndex(headers, h => h == key);
            if (index >= 0 && index < cells.Length)
            {
                return cells[index].Trim();
            }
        }

        return null;
    }

    private static string NormalizeHeader(string? value) =>
        PersianDateFormatting.ToWesternDigits(value?.Trim().ToLowerInvariant() ?? "")
            .Replace(" ", "", StringComparison.Ordinal);

    private sealed class AssetImportRow
    {
        public string? AssetCode { get; init; }
        public string? Name { get; init; }
        public string? CategoryCode { get; init; }
        public string? PurchasePrice { get; init; }
        public string? PurchaseDateShamsi { get; init; }
        public string? Location { get; init; }
        public string? BrandModel { get; init; }
        public string? SerialNumber { get; init; }
        public string? UnitCode { get; init; }
        public string? Supplier { get; init; }
        public string? InvoiceNumber { get; init; }
        public string? Notes { get; init; }
    }
}