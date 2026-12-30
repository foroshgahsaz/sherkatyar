namespace Modiresho.Web.Services;

/// <summary>یک ردیف ورود اموال (اکسل فارسی یا ثبت دستی).</summary>
public sealed class AssetImportLine
{
  public string? RowIndex { get; set; }
  public string? AssetCode { get; set; }
  public string? Name { get; set; }
  public string? BrandModel { get; set; }
  public int Quantity { get; set; } = 1;
  /// <summary>متن ستون «محل استقرار / واحد».</summary>
  public string? LocationOrUnit { get; set; }
  public string? AssigneeName { get; set; }

  public string? CategoryCode { get; set; }
  public string? PurchasePrice { get; set; }
  public string? PurchaseDateShamsi { get; set; }
  public string? SerialNumber { get; set; }
  public string? UnitCode { get; set; }
  public string? Supplier { get; set; }
  public string? InvoiceNumber { get; set; }
  public string? Notes { get; set; }
  public int? CategoryId { get; set; }
  public int? AssigneeEmployeeId { get; set; }
  public int? OrganizationalUnitId { get; set; }
}