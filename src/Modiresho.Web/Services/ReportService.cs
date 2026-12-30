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
        sb.AppendLine("ردیف,نام اموال,برند / مدل,محل استقرار / واحد,مسئول تحویل‌گیرنده,گروه,قیمت,ارزش دفتری,کد سیستم");
        var index = 1;
        foreach (var row in rows)
        {
            var location = string.IsNullOrWhiteSpace(row.Location)
                ? row.OrganizationalUnit?.Name
                : row.Location;
            sb.AppendLine($"{index},{row.Name},{row.BrandModel},{location},{row.AssignedEmployee?.FullName},{row.Category?.Name},{row.PurchasePrice},{row.BookValue},{row.AssetCode}");
            index++;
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