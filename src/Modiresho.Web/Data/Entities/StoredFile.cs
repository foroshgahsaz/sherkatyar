namespace Modiresho.Web.Data.Entities;

public sealed class StoredFile
{
    public int Id { get; set; }

    public required string OriginalFileName { get; set; }

    public required string RelativePath { get; set; }

    public string? ContentType { get; set; }

    public long SizeBytes { get; set; }

    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

    public int? UploadedByUserId { get; set; }
}