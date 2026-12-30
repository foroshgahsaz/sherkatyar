using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class LeaveQuotaService(ModireshoDbContext db)
{
    public const string DefaultYearShamsi = "۱۴۰۴";

    public async Task<decimal> GetRemainingDaysAsync(int employeeId, int leaveTypeId, string yearShamsi, CancellationToken cancellationToken = default)
    {
        var balance = await db.LeaveBalances.AsNoTracking()
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.LeaveTypeId == leaveTypeId && b.YearShamsi == yearShamsi, cancellationToken);

        if (balance is null)
        {
            return 0;
        }

        return balance.QuotaDays - balance.UsedDays;
    }

    public async Task ConsumeDaysAsync(int employeeId, int leaveTypeId, string yearShamsi, decimal days, CancellationToken cancellationToken = default)
    {
        var balance = await db.LeaveBalances
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.LeaveTypeId == leaveTypeId && b.YearShamsi == yearShamsi, cancellationToken);

        if (balance is null)
        {
            balance = new LeaveBalance
            {
                EmployeeId = employeeId,
                LeaveTypeId = leaveTypeId,
                YearShamsi = yearShamsi,
                QuotaDays = 0,
                UsedDays = 0,
            };
            db.LeaveBalances.Add(balance);
        }

        balance.UsedDays += days;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SyncTeamCalendarAsync(LeaveRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EmployeeId is null || request.Status != LeaveWorkflowStatus.Approved)
        {
            return;
        }

        var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == request.EmployeeId, cancellationToken);
        db.TeamLeaveDays.Add(new TeamLeaveDay
        {
            EmployeeId = request.EmployeeId.Value,
            OrganizationalUnitId = employee?.OrganizationalUnitId,
            DateShamsi = request.FromDateShamsi,
            LeaveTypeName = request.LeaveType,
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}