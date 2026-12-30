namespace Modiresho.Web.Data.Entities;

public sealed class AssetCategory
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Code { get; set; }
}