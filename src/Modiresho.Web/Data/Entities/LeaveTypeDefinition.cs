namespace Modiresho.Web.Data.Entities;

public sealed class LeaveTypeDefinition
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public bool CountsAgainstAnnualQuota { get; set; } = true;

    public bool IsActive { get; set; } = true;
}