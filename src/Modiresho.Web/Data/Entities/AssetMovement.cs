namespace Modiresho.Web.Data.Entities;

public sealed class AssetMovement
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public AssetItem? Asset { get; set; }

    public AssetMovementType MovementType { get; set; }

    public int? FromEmployeeId { get; set; }

    public int? ToEmployeeId { get; set; }

    public string? FromLocation { get; set; }

    public string? ToLocation { get; set; }

    public string DateShamsi { get; set; } = "";

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}