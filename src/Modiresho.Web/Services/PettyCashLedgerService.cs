using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class PettyCashLedgerService(ModireshoDbContext db)
{
    public async Task ApplyApprovedExpenseAsync(int expenseId, CancellationToken cancellationToken = default)
    {
        var expense = await db.PettyCashExpenses
            .Include(e => e.Fund)
            .FirstOrDefaultAsync(e => e.Id == expenseId, cancellationToken);

        if (expense?.Fund is null || expense.Status != LeaveWorkflowStatus.Approved)
        {
            return;
        }

        if (await db.PettyCashFundTransactions.AnyAsync(t => t.RelatedExpenseId == expenseId, cancellationToken))
        {
            return;
        }

        expense.Fund.BalanceAmount = Math.Max(0, expense.Fund.BalanceAmount - expense.TotalAmount);
        db.PettyCashFundTransactions.Add(new PettyCashFundTransaction
        {
            PettyCashFundId = expense.Fund.Id,
            Kind = PettyCashTransactionKind.ExpenseApproved,
            Amount = -expense.TotalAmount,
            DateShamsi = expense.ExpenseDateShamsi,
            Description = expense.Title,
            RelatedExpenseId = expense.Id,
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RechargeAsync(int fundId, decimal amount, string dateShamsi, string? description, CancellationToken cancellationToken = default)
    {
        var fund = await db.PettyCashFunds.FirstOrDefaultAsync(f => f.Id == fundId, cancellationToken)
            ?? throw new InvalidOperationException("صندوق یافت نشد.");

        fund.BalanceAmount = Math.Min(fund.CeilingAmount, fund.BalanceAmount + amount);
        db.PettyCashFundTransactions.Add(new PettyCashFundTransaction
        {
            PettyCashFundId = fundId,
            Kind = PettyCashTransactionKind.Recharge,
            Amount = amount,
            DateShamsi = dateShamsi,
            Description = description,
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SettleAsync(int fundId, decimal amount, string dateShamsi, string? description, CancellationToken cancellationToken = default)
    {
        var fund = await db.PettyCashFunds.FirstOrDefaultAsync(f => f.Id == fundId, cancellationToken)
            ?? throw new InvalidOperationException("صندوق یافت نشد.");

        fund.BalanceAmount = Math.Max(0, fund.BalanceAmount - amount);
        db.PettyCashFundTransactions.Add(new PettyCashFundTransaction
        {
            PettyCashFundId = fundId,
            Kind = PettyCashTransactionKind.Settlement,
            Amount = -amount,
            DateShamsi = dateShamsi,
            Description = description,
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}