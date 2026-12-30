using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;
using Modiresho.Web.Services;

namespace Modiresho.Web.Workspace;

public sealed class LeaveWorkflowService(
    ModireshoDbContext db,
    LeaveQuotaService leaveQuota,
    PettyCashLedgerService pettyLedger)
{
    public async Task<bool> AdvanceApprovalAsync(int leaveRequestId, CancellationToken cancellationToken = default)
    {
        var request = await db.LeaveRequests.FirstOrDefaultAsync(r => r.Id == leaveRequestId, cancellationToken);
        if (request is null)
        {
            return false;
        }

        request.Status = Advance(request.Status);
        if (request.Status == LeaveWorkflowStatus.Approved)
        {
            if (request.EmployeeId is int employeeId && request.LeaveTypeId is int typeId)
            {
                await leaveQuota.ConsumeDaysAsync(employeeId, typeId, LeaveQuotaService.DefaultYearShamsi, request.DayCount, cancellationToken);
            }

            await leaveQuota.SyncTeamCalendarAsync(request, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RejectAsync(int leaveRequestId, CancellationToken cancellationToken = default)
    {
        var request = await db.LeaveRequests.FirstOrDefaultAsync(r => r.Id == leaveRequestId, cancellationToken);
        if (request is null)
        {
            return false;
        }

        if (request.Status is LeaveWorkflowStatus.Approved or LeaveWorkflowStatus.Rejected)
        {
            return false;
        }

        request.Status = LeaveWorkflowStatus.Rejected;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> AdvancePettyApprovalAsync(int expenseId, CancellationToken cancellationToken = default)
    {
        var expense = await db.PettyCashExpenses.FirstOrDefaultAsync(e => e.Id == expenseId, cancellationToken);
        if (expense is null)
        {
            return false;
        }

        expense.Status = Advance(expense.Status);
        await db.SaveChangesAsync(cancellationToken);

        if (expense.Status == LeaveWorkflowStatus.Approved)
        {
            await pettyLedger.ApplyApprovedExpenseAsync(expenseId, cancellationToken);
        }

        return true;
    }

    public async Task<bool> RejectPettyAsync(int expenseId, CancellationToken cancellationToken = default)
    {
        var expense = await db.PettyCashExpenses.FirstOrDefaultAsync(e => e.Id == expenseId, cancellationToken);
        if (expense is null)
        {
            return false;
        }

        if (expense.Status is LeaveWorkflowStatus.Approved or LeaveWorkflowStatus.Rejected)
        {
            return false;
        }

        expense.Status = LeaveWorkflowStatus.Rejected;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static LeaveWorkflowStatus Advance(LeaveWorkflowStatus status) =>
        status switch
        {
            LeaveWorkflowStatus.PendingSupervisor => LeaveWorkflowStatus.PendingHr,
            LeaveWorkflowStatus.PendingHr => LeaveWorkflowStatus.PendingUnitManager,
            LeaveWorkflowStatus.PendingUnitManager => LeaveWorkflowStatus.PendingChiefExecutive,
            LeaveWorkflowStatus.PendingChiefExecutive => LeaveWorkflowStatus.Approved,
            _ => status,
        };

    public static string DescribeStatus(LeaveWorkflowStatus status) => status switch
    {
        LeaveWorkflowStatus.PendingSupervisor => "در انتظار سرپرست",
        LeaveWorkflowStatus.PendingHr => "در انتظار منابع انسانی",
        LeaveWorkflowStatus.PendingUnitManager => "در انتظار مدیر واحد",
        LeaveWorkflowStatus.PendingChiefExecutive => "در انتظار مدیرعامل",
        LeaveWorkflowStatus.Approved => "تأیید نهایی",
        LeaveWorkflowStatus.Rejected => "رد شده",
        LeaveWorkflowStatus.Draft => "پیش‌نویس",
        _ => status.ToString(),
    };
}