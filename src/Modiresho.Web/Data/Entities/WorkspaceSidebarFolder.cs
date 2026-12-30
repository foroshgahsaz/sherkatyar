namespace Modiresho.Web.Data.Entities;

public sealed class WorkspaceSidebarFolder
{
    public int Id { get; set; }

    public required string Title { get; set; }

    public int SortOrder { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}