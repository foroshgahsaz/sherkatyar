namespace Modiresho.Web.Data.Entities;

public sealed class OrganizationalUnit
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Code { get; set; }
}