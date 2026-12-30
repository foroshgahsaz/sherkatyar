namespace Modiresho.Web.Data.Entities;

public enum PettyCashTransactionKind
{
    ExpenseApproved = 0,
    Settlement = 1,
    Recharge = 2,
}

public sealed class PettyCashFundTransaction
{
    public int Id { get; set; }

    public int PettyCashFundId { get; set; }

    public PettyCashFund? Fund { get; set; }

    public PettyCashTransactionKind Kind { get; set; }

    public decimal Amount { get; set; }

    public string DateShamsi { get; set; } = "";

    public string? Description { get; set; }

    public int? RelatedExpenseId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}