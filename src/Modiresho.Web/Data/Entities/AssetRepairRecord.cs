namespace Modiresho.Web.Data.Entities;

public sealed class AssetRepairRecord
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public AssetItem? Asset { get; set; }

    public string DateShamsi { get; set; } = "";

    public decimal Cost { get; set; }

    public string? Contractor { get; set; }

    public string? Description { get; set; }
}