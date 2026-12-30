namespace Modiresho.Web.Data.Entities;

public sealed class AssetInventorySession
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public string StartDateShamsi { get; set; } = "";

    public string? EndDateShamsi { get; set; }

    public bool IsClosed { get; set; }

    public List<AssetInventoryLine> Lines { get; set; } = [];
}

public sealed class AssetInventoryLine
{
    public int Id { get; set; }

    public int SessionId { get; set; }

    public int? AssetId { get; set; }

    public AssetItem? Asset { get; set; }

    public string? ScannedCode { get; set; }

    public bool IsFound { get; set; }

    public bool HasDiscrepancy { get; set; }

    public string? Notes { get; set; }
}