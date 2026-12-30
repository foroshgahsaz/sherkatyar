namespace Modiresho.Web.Data.Entities;

/// <summary>نمای تقویم تیمی — روزهای مرخصی تأییدشده</summary>
public sealed class TeamLeaveDay
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public int? OrganizationalUnitId { get; set; }

    public required string DateShamsi { get; set; }

    public required string LeaveTypeName { get; set; }
}