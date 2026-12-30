namespace Modiresho.Web.Data.Entities;

public sealed class LeaveBalance
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public int LeaveTypeId { get; set; }

    public LeaveTypeDefinition? LeaveType { get; set; }

  /// <summary>سال شمسی، مثلاً ۱۴۰۴</summary>
    public required string YearShamsi { get; set; }

    public decimal QuotaDays { get; set; }

    public decimal UsedDays { get; set; }
}