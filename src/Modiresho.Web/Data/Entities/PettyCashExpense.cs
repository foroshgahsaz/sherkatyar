namespace Modiresho.Web.Data.Entities;

public sealed class PettyCashExpense
{
    public int Id { get; set; }

    public int PettyCashFundId { get; set; }

    public PettyCashFund? Fund { get; set; }

    public int? RequesterEmployeeId { get; set; }

    public Employee? Requester { get; set; }

    public required string Title { get; set; }

    public string ExpenseDateShamsi { get; set; } = "";

    public decimal TotalAmount { get; set; }

    public string? ProjectCode { get; set; }

    public string? CostCenter { get; set; }

    public LeaveWorkflowStatus Status { get; set; } = LeaveWorkflowStatus.PendingSupervisor;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<PettyCashExpenseLine> Lines { get; set; } = [];
}