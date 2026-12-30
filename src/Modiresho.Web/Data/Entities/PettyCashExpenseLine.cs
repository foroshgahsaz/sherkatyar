namespace Modiresho.Web.Data.Entities;

public sealed class PettyCashExpenseLine
{
    public int Id { get; set; }

    public int PettyCashExpenseId { get; set; }

    public required string Description { get; set; }

    public decimal Amount { get; set; }

    public string? AttachmentNote { get; set; }
}