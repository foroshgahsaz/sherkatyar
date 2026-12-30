using System.Text;
using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;

namespace Modiresho.Web.Services;

public sealed class ReportService(ModireshoDbContext db)
{
    public async Task<byte[]> LeaveBalancesCsvAsync(CancellationToken cancellationToken = default)
    {
        var rows = await db.LeaveBalances.AsNoTracking()
            .Include(b => b.Employee)
            .Include(b => b.LeaveType)
            .OrderBy(b => b.Employee!.FullName)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("کد پرسنلی,نام,نوع مرخصی,سال,سقف,مصرف,مانده");
        foreach (var row in rows)
        {
            var remaining = row.QuotaDays - row.UsedDays;
            sb.AppendLine($"{row.Employee?.PersonnelCode},{row.Employee?.FullName},{row.LeaveType?.Name},{row.YearShamsi},{row.QuotaDays},{row.UsedDays},{remaining}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> AssetsCsvAsync(CancellationToken cancellationToken = default)
    {
        var rows = await db.Assets.AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.AssignedEmployee)
            .Include(a => a.OrganizationalUnit)
            .OrderBy(a => a.AssetCode)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("کد,نام,گروه,واحد,تحویل,قیمت,ارزش دفتری,محل");
        foreach (var row in rows)
        {
            sb.AppendLine($"{row.AssetCode},{row.Name},{row.Category?.Name},{row.OrganizationalUnit?.Name},{row.AssignedEmployee?.FullName},{row.PurchasePrice},{row.BookValue},{row.Location}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> PettyCashCsvAsync(CancellationToken cancellationToken = default)
    {
        var funds = await db.PettyCashFunds.AsNoTracking().Include(f => f.Custodian).ToListAsync(cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("صندوق,تنخواه‌دار,سقف,مانده");
        foreach (var fund in funds)
        {
            sb.AppendLine($"{fund.Name},{fund.Custodian?.FullName},{fund.CeilingAmount},{fund.BalanceAmount}");
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}