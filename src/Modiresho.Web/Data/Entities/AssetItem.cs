namespace Modiresho.Web.Data.Entities;

public enum AssetStatus
{
    Active = 0,
    InRepair = 1,
    Retired = 2,
    AssignedOnLoan = 3,
    Transferred = 4,
}

public sealed class AssetItem
{
    public int Id { get; set; }

    public required string AssetCode { get; set; }

    public required string Name { get; set; }

    public int? CategoryId { get; set; }

    public AssetCategory? Category { get; set; }

    public string? BrandModel { get; set; }

    public string? SerialNumber { get; set; }

    public string? Location { get; set; }

    public int? OrganizationalUnitId { get; set; }

    public OrganizationalUnit? OrganizationalUnit { get; set; }

    public AssetStatus Status { get; set; } = AssetStatus.Active;

    public string? PurchaseDateShamsi { get; set; }

    public decimal? PurchasePrice { get; set; }

    public string? Supplier { get; set; }

    public string? InvoiceNumber { get; set; }

    public DepreciationMethod DepreciationMethod { get; set; } = DepreciationMethod.StraightLine;

    public decimal AnnualDepreciationRatePercent { get; set; } = 20;

    public decimal? BookValue { get; set; }

    public string? WarrantyEndShamsi { get; set; }

    public string? InsuranceEndShamsi { get; set; }

    public int? AssignedEmployeeId { get; set; }

    public Employee? AssignedEmployee { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}