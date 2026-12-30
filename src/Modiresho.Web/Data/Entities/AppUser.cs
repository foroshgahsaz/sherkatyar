namespace Modiresho.Web.Data.Entities;

public enum AppRole
{
    Admin = 0,
    Employee = 1,
    Supervisor = 2,
    Hr = 3,
    UnitManager = 4,
    ChiefExecutive = 5,
    Developer = 6,
}

public sealed class AppUser
{
    public int Id { get; set; }

    public required string Username { get; set; }

    public required string PasswordHash { get; set; }

    public required string DisplayName { get; set; }

    public AppRole Role { get; set; } = AppRole.Employee;

    public int? EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public bool IsActive { get; set; } = true;
}