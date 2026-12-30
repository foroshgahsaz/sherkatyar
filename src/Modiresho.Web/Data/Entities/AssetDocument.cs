namespace Modiresho.Web.Data.Entities;

public sealed class AssetDocument
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public AssetItem? Asset { get; set; }

    public AssetDocumentKind Kind { get; set; }

    public int StoredFileId { get; set; }

    public StoredFile? File { get; set; }
}