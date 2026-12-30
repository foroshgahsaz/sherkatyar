namespace Modiresho.Web.Data.Entities;

public sealed class KanbanTaskAttachment
{
    public int Id { get; set; }

    public int KanbanTaskId { get; set; }

    public KanbanTask? KanbanTask { get; set; }

    public int StoredFileId { get; set; }

    public StoredFile? StoredFile { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}