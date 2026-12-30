namespace Modiresho.Web.Data.Entities;

public sealed class EmploymentContract
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public int Version { get; set; } = 1;

    public required string JobTitle { get; set; }

    public required string StartDateShamsi { get; set; }

    public string? EndDateShamsi { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}