namespace Modiresho.Web.Data.Entities;

public sealed class KanbanBoard
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public int? OrganizationalUnitId { get; set; }

    public OrganizationalUnit? OrganizationalUnit { get; set; }

    public bool IsDefault { get; set; }

    public List<KanbanColumn> Columns { get; set; } = [];
}