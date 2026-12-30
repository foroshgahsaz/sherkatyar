using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ModireshoDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.OrganizationalUnits.AnyAsync(cancellationToken))
        {
            db.OrganizationalUnits.AddRange(
                new OrganizationalUnit { Name = "فروش", Code = "SALES" },
                new OrganizationalUnit { Name = "اداری", Code = "ADMIN" },
                new OrganizationalUnit { Name = "بازرگانی", Code = "TRADE" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.LeaveTypes.AnyAsync(cancellationToken))
        {
            db.LeaveTypes.AddRange(
                new LeaveTypeDefinition { Name = "استحقاقی", CountsAgainstAnnualQuota = true },
                new LeaveTypeDefinition { Name = "استعلاجی", CountsAgainstAnnualQuota = false },
                new LeaveTypeDefinition { Name = "بدون حقوق", CountsAgainstAnnualQuota = false },
                new LeaveTypeDefinition { Name = "ماموریت", CountsAgainstAnnualQuota = false });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Employees.AnyAsync(cancellationToken))
        {
            var sales = await db.OrganizationalUnits.FirstAsync(u => u.Code == "SALES", cancellationToken);
            var admin = await db.OrganizationalUnits.FirstAsync(u => u.Code == "ADMIN", cancellationToken);

            db.Employees.AddRange(
                new Employee
                {
                    PersonnelCode = "P-1001",
                    FullName = "سارا محمدی",
                    OrganizationalUnitId = sales.Id,
                    JobTitle = "کارشناس فروش",
                    HireDateShamsi = "۱۴۰۱/۰۳/۱۵",
                    AvatarLetter = "س",
                    AvatarColor = "#a4262c",
                },
                new Employee
                {
                    PersonnelCode = "P-1002",
                    FullName = "رضا احمدی",
                    OrganizationalUnitId = sales.Id,
                    JobTitle = "سرپرست فروش",
                    HireDateShamsi = "۱۳۹۸/۰۷/۰۱",
                    AvatarLetter = "ر",
                    AvatarColor = "#008272",
                },
                new Employee
                {
                    PersonnelCode = "P-1003",
                    FullName = "حسین کریمی",
                    OrganizationalUnitId = admin.Id,
                    JobTitle = "تنخواه‌دار",
                    HireDateShamsi = "۱۳۹۹/۱۱/۲۰",
                    AvatarLetter = "ح",
                    AvatarColor = "#0078d4",
                });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.PettyCashFunds.AnyAsync(cancellationToken))
        {
            var custodian = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1003", cancellationToken);
            db.PettyCashFunds.AddRange(
                new PettyCashFund
                {
                    Name = "صندوق فروش",
                    CustodianEmployeeId = custodian.Id,
                    CeilingAmount = 50_000_000,
                    BalanceAmount = 42_350_000,
                },
                new PettyCashFund
                {
                    Name = "صندوق اداری",
                    CeilingAmount = 20_000_000,
                    BalanceAmount = 18_100_000,
                });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.AssetCategories.AnyAsync(cancellationToken))
        {
            db.AssetCategories.AddRange(
                new AssetCategory { Name = "رایانه و لوازم جانبی", Code = "IT" },
                new AssetCategory { Name = "اثاثه اداری", Code = "FURN" },
                new AssetCategory { Name = "خودرو", Code = "VEH" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Assets.AnyAsync(cancellationToken))
        {
            var it = await db.AssetCategories.FirstAsync(c => c.Code == "IT", cancellationToken);
            var sales = await db.OrganizationalUnits.FirstAsync(u => u.Code == "SALES", cancellationToken);
            var sara = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1001", cancellationToken);

            db.Assets.Add(
                new AssetItem
                {
                    AssetCode = "A-1042",
                    Name = "لپ‌تاپ Lenovo T14",
                    CategoryId = it.Id,
                    BrandModel = "Lenovo ThinkPad T14",
                    SerialNumber = "PF2ABC12",
                    Location = "واحد فروش",
                    OrganizationalUnitId = sales.Id,
                    AssignedEmployeeId = sara.Id,
                    PurchaseDateShamsi = "۱۴۰۳/۰۵/۲۰",
                    PurchasePrice = 850_000_000,
                    Supplier = "شرکت سخت‌افزار پارس",
                    Status = AssetStatus.Active,
                });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.PettyCashExpenses.AnyAsync(cancellationToken))
        {
            var fund = await db.PettyCashFunds.FirstAsync(f => f.Name == "صندوق فروش", cancellationToken);
            var custodian = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1003", cancellationToken);

            db.PettyCashExpenses.Add(
                new PettyCashExpense
                {
                    PettyCashFundId = fund.Id,
                    RequesterEmployeeId = custodian.Id,
                    Title = "خرید نوشت‌افزار",
                    ExpenseDateShamsi = "۱۴۰۴/۱۰/۰۷",
                    TotalAmount = 350_000,
                    Status = LeaveWorkflowStatus.PendingUnitManager,
                    Lines =
                    [
                        new PettyCashExpenseLine
                        {
                            Description = "کاغذ A4 و خودکار",
                            Amount = 350_000,
                            AttachmentNote = "فاکتور فروشگاه",
                        },
                    ],
                });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.LeaveRequests.AnyAsync(cancellationToken))
        {
            db.LeaveRequests.AddRange(
                new LeaveRequest
                {
                    EmployeeName = "سارا محمدی",
                    LeaveType = "استحقاقی",
                    FromDateShamsi = "۱۴۰۴/۱۰/۱۵",
                    ToDateShamsi = "۱۴۰۴/۱۰/۱۷",
                    Subject = "مرخصی استحقاقی · مسیر تأیید: سرپرست → مدیر واحد → مدیرعامل",
                    Status = LeaveWorkflowStatus.PendingUnitManager,
                    AvatarLetter = "س",
                    AvatarColor = "#a4262c",
                },
                new LeaveRequest
                {
                    EmployeeName = "رضا احمدی",
                    LeaveType = "ماموریت",
                    FromDateShamsi = "۱۴۰۴/۱۰/۰۹",
                    ToDateShamsi = "۱۴۰۴/۱۰/۰۹",
                    Subject = "ماموریت اداری واحد فروش",
                    Status = LeaveWorkflowStatus.PendingChiefExecutive,
                    AvatarLetter = "ر",
                    AvatarColor = "#008272",
                },
                new LeaveRequest
                {
                    EmployeeName = "مریم حسینی",
                    LeaveType = "استعلاجی",
                    FromDateShamsi = "۱۴۰۴/۰۹/۲۸",
                    ToDateShamsi = "۱۴۰۴/۰۹/۲۹",
                    Subject = "استعلاجی · تأیید نهایی شده",
                    Status = LeaveWorkflowStatus.Approved,
                    AvatarLetter = "م",
                    AvatarColor = "#8764b8",
                });

            await db.SaveChangesAsync(cancellationToken);
        }
    }
}