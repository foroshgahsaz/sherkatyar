namespace Modiresho.Web.Data.Entities;

public sealed class Employee
{
    public int Id { get; set; }

    public required string PersonnelCode { get; set; }

    public required string FullName { get; set; }

    public int? OrganizationalUnitId { get; set; }

    public OrganizationalUnit? OrganizationalUnit { get; set; }

    public string? JobTitle { get; set; }

    public string HireDateShamsi { get; set; } = "";

    public string? Phone { get; set; }

    public string? EmergencyContact { get; set; }

    public bool IsActive { get; set; } = true;

    public string AvatarLetter { get; set; } = "؟";

    public string AvatarColor { get; set; } = "#0078d4";
}