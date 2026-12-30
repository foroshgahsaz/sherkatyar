namespace Modiresho.Web.Data.Entities;

public sealed class KanbanColumn
{
    public int Id { get; set; }

    public int BoardId { get; set; }

    public KanbanBoard? Board { get; set; }

    public required string Title { get; set; }

    public int SortOrder { get; set; }

    public int? WipLimit { get; set; }
}