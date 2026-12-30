namespace Modiresho.Web.Data.Entities;

public sealed class LeaveRequest
{
    public int Id { get; set; }

    public int? EmployeeId { get; set; }

    public Employee? Employee { get; set; }

    public int? LeaveTypeId { get; set; }

    public required string EmployeeName { get; set; }

    public required string LeaveType { get; set; }

    public required string FromDateShamsi { get; set; }

    public required string ToDateShamsi { get; set; }

    public decimal DayCount { get; set; } = 1;

    public required string Subject { get; set; }

    public LeaveWorkflowStatus Status { get; set; }

    public string AvatarLetter { get; set; } = "؟";

    public string AvatarColor { get; set; } = "#0078d4";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public enum LeaveWorkflowStatus
{
    Draft = 0,
    PendingSupervisor = 10,
    PendingHr = 20,
    PendingUnitManager = 30,
    PendingChiefExecutive = 40,
    Approved = 50,
    Rejected = 60,
}