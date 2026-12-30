using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Auth;
using Modiresho.Web.Data.Entities;
using Modiresho.Web.Services;

namespace Modiresho.Web.Data;

public static class DatabaseSeeder
{
    public const string DefaultPassword = "modiresho123";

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

            var sara = new Employee
            {
                PersonnelCode = "P-1001",
                FullName = "سارا محمدی",
                OrganizationalUnitId = sales.Id,
                JobTitle = "کارشناس فروش",
                HireDateShamsi = "۱۴۰۱/۰۳/۱۵",
                Phone = "09120000001",
                EmergencyContact = "مادر — 09121111111",
                AvatarLetter = "س",
                AvatarColor = "#a4262c",
            };
            var reza = new Employee
            {
                PersonnelCode = "P-1002",
                FullName = "رضا احمدی",
                OrganizationalUnitId = sales.Id,
                JobTitle = "سرپرست فروش",
                HireDateShamsi = "۱۳۹۸/۰۷/۰۱",
                AvatarLetter = "ر",
                AvatarColor = "#008272",
            };
            var hussein = new Employee
            {
                PersonnelCode = "P-1003",
                FullName = "حسین کریمی",
                OrganizationalUnitId = admin.Id,
                JobTitle = "تنخواه‌دار",
                HireDateShamsi = "۱۳۹۹/۱۱/۲۰",
                AvatarLetter = "ح",
                AvatarColor = "#0078d4",
            };
            db.Employees.AddRange(sara, reza, hussein);
            await db.SaveChangesAsync(cancellationToken);

            db.EmploymentContracts.AddRange(
                new EmploymentContract
                {
                    EmployeeId = sara.Id,
                    Version = 1,
                    JobTitle = sara.JobTitle!,
                    StartDateShamsi = sara.HireDateShamsi,
                    EndDateShamsi = "۱۴۰۵/۰۳/۱۴",
                },
                new EmploymentContract
                {
                    EmployeeId = reza.Id,
                    Version = 1,
                    JobTitle = reza.JobTitle!,
                    StartDateShamsi = reza.HireDateShamsi,
                });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Users.AnyAsync(cancellationToken))
        {
            var sara = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1001", cancellationToken);
            var reza = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1002", cancellationToken);
            var hussein = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1003", cancellationToken);
            var hash = PasswordHasher.Hash(DefaultPassword);

            db.Users.AddRange(
                new AppUser { Username = "admin", DisplayName = "مدیر سیستم", Role = AppRole.Admin, PasswordHash = hash },
                new AppUser { Username = "sara", DisplayName = sara.FullName, Role = AppRole.Employee, EmployeeId = sara.Id, PasswordHash = hash },
                new AppUser { Username = "reza", DisplayName = reza.FullName, Role = AppRole.Supervisor, EmployeeId = reza.Id, PasswordHash = hash },
                new AppUser { Username = "hr", DisplayName = "منابع انسانی", Role = AppRole.Hr, PasswordHash = hash },
                new AppUser { Username = "manager", DisplayName = "مدیر واحد فروش", Role = AppRole.UnitManager, PasswordHash = hash },
                new AppUser { Username = "ceo", DisplayName = "مدیرعامل", Role = AppRole.ChiefExecutive, PasswordHash = hash },
                new AppUser { Username = "hussein", DisplayName = hussein.FullName, Role = AppRole.Employee, EmployeeId = hussein.Id, PasswordHash = hash },
                new AppUser { Username = "dev", DisplayName = "توسعه‌دهنده", Role = AppRole.Developer, PasswordHash = hash });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.LeaveBalances.AnyAsync(cancellationToken))
        {
            var annual = await db.LeaveTypes.FirstAsync(t => t.Name == "استحقاقی", cancellationToken);
            foreach (var employee in await db.Employees.ToListAsync(cancellationToken))
            {
                db.LeaveBalances.Add(new LeaveBalance
                {
                    EmployeeId = employee.Id,
                    LeaveTypeId = annual.Id,
                    YearShamsi = LeaveQuotaService.DefaultYearShamsi,
                    QuotaDays = 26,
                    UsedDays = employee.PersonnelCode == "P-1001" ? 2 : 0,
                });
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.PettyCashFunds.AnyAsync(cancellationToken))
        {
            var custodian = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1003", cancellationToken);
            db.PettyCashFunds.AddRange(
                new PettyCashFund { Name = "صندوق فروش", CustodianEmployeeId = custodian.Id, CeilingAmount = 50_000_000, BalanceAmount = 42_350_000 },
                new PettyCashFund { Name = "صندوق اداری", CeilingAmount = 20_000_000, BalanceAmount = 18_100_000 });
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

            var asset = new AssetItem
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
                InvoiceNumber = "INV-4401",
                Status = AssetStatus.Active,
                DepreciationMethod = DepreciationMethod.StraightLine,
                AnnualDepreciationRatePercent = 20,
            };
            db.Assets.Add(asset);
            await db.SaveChangesAsync(cancellationToken);

            db.AssetMovements.Add(new AssetMovement
            {
                AssetId = asset.Id,
                MovementType = AssetMovementType.Assign,
                ToEmployeeId = sara.Id,
                ToLocation = asset.Location,
                DateShamsi = asset.PurchaseDateShamsi ?? "",
                Notes = "تحویل اولیه",
            });
            db.AssetRepairs.Add(new AssetRepairRecord
            {
                AssetId = asset.Id,
                DateShamsi = "۱۴۰۴/۰۶/۰۱",
                Cost = 1_200_000,
                Contractor = "خدمات رایانه پارس",
                Description = "تعویض کیبورد",
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.PettyCashExpenses.AnyAsync(cancellationToken))
        {
            var fund = await db.PettyCashFunds.FirstAsync(f => f.Name == "صندوق فروش", cancellationToken);
            var custodian = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1003", cancellationToken);

            db.PettyCashExpenses.Add(new PettyCashExpense
            {
                PettyCashFundId = fund.Id,
                RequesterEmployeeId = custodian.Id,
                Title = "خرید نوشت‌افزار",
                ExpenseDateShamsi = "۱۴۰۴/۱۰/۰۷",
                TotalAmount = 350_000,
                CostCenter = "فروش",
                Status = LeaveWorkflowStatus.PendingUnitManager,
                Lines =
                [
                    new PettyCashExpenseLine { Description = "کاغذ A4", Amount = 250_000, CostCenter = "فروش" },
                    new PettyCashExpenseLine { Description = "خودکار", Amount = 100_000, CostCenter = "فروش" },
                ],
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.LeaveRequests.AnyAsync(cancellationToken))
        {
            var sara = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1001", cancellationToken);
            var annual = await db.LeaveTypes.FirstAsync(t => t.Name == "استحقاقی", cancellationToken);

            db.LeaveRequests.AddRange(
                new LeaveRequest
                {
                    EmployeeId = sara.Id,
                    LeaveTypeId = annual.Id,
                    EmployeeName = sara.FullName,
                    LeaveType = annual.Name,
                    FromDateShamsi = "۱۴۰۴/۱۰/۱۵",
                    ToDateShamsi = "۱۴۰۴/۱۰/۱۷",
                    DayCount = 3,
                    Subject = "مرخصی استحقاقی · سرپرست → HR → مدیر واحد → مدیرعامل",
                    Status = LeaveWorkflowStatus.PendingHr,
                    AvatarLetter = "س",
                    AvatarColor = "#a4262c",
                },
                new LeaveRequest
                {
                    EmployeeName = "رضا احمدی",
                    LeaveType = "ماموریت",
                    FromDateShamsi = "۱۴۰۴/۱۰/۰۹",
                    ToDateShamsi = "۱۴۰۴/۱۰/۰۹",
                    DayCount = 1,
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
                    DayCount = 2,
                    Subject = "استعلاجی · تأیید نهایی شده",
                    Status = LeaveWorkflowStatus.Approved,
                    AvatarLetter = "م",
                    AvatarColor = "#8764b8",
                });
            await db.SaveChangesAsync(cancellationToken);

            var approved = await db.LeaveRequests.FirstOrDefaultAsync(r => r.Status == LeaveWorkflowStatus.Approved, cancellationToken);
            if (approved is not null && approved.EmployeeId is int employeeId)
            {
                var employee = await db.Employees.AsNoTracking().FirstAsync(e => e.Id == employeeId, cancellationToken);
                db.TeamLeaveDays.Add(new TeamLeaveDay
                {
                    EmployeeId = employeeId,
                    OrganizationalUnitId = employee.OrganizationalUnitId,
                    DateShamsi = approved.FromDateShamsi,
                    LeaveTypeName = approved.LeaveType,
                });
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        if (!await db.TeamLeaveDays.AnyAsync(cancellationToken))
        {
            var sample = await db.LeaveRequests.FirstOrDefaultAsync(r => r.Status == LeaveWorkflowStatus.Approved, cancellationToken);
            if (sample?.EmployeeId is int eid)
            {
                var employee = await db.Employees.AsNoTracking().FirstAsync(e => e.Id == eid, cancellationToken);
                db.TeamLeaveDays.Add(new TeamLeaveDay
                {
                    EmployeeId = eid,
                    OrganizationalUnitId = employee.OrganizationalUnitId,
                    DateShamsi = sample.FromDateShamsi,
                    LeaveTypeName = sample.LeaveType,
                });
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        if (!await db.AssetInventorySessions.AnyAsync(cancellationToken))
        {
            var assets = await db.Assets.ToListAsync(cancellationToken);
            db.AssetInventorySessions.Add(new AssetInventorySession
            {
                Title = "موجودی‌گیری پاییز ۱۴۰۴",
                StartDateShamsi = "۱۴۰۴/۰۷/۰۱",
                Lines = assets.Select(a => new AssetInventoryLine
                {
                    AssetId = a.Id,
                    ScannedCode = a.AssetCode,
                    IsFound = true,
                }).ToList(),
            });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.KanbanBoards.AnyAsync(cancellationToken))
        {
            var sales = await db.OrganizationalUnits.FirstAsync(u => u.Code == "SALES", cancellationToken);
            var sara = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1001", cancellationToken);
            var reza = await db.Employees.FirstAsync(e => e.PersonnelCode == "P-1002", cancellationToken);
            var adminUser = await db.Users.FirstAsync(u => u.Username == "admin", cancellationToken);

            var board = new KanbanBoard
            {
                Name = "برد کاری شرکت نمونه پارس",
                OrganizationalUnitId = sales.Id,
                IsDefault = true,
                Columns =
                [
                    new KanbanColumn { Title = "بک‌لاگ", SortOrder = 1, WipLimit = null },
                    new KanbanColumn { Title = "برای انجام", SortOrder = 2, WipLimit = 10 },
                    new KanbanColumn { Title = "در حال انجام", SortOrder = 3, WipLimit = 5 },
                    new KanbanColumn { Title = "بازبینی", SortOrder = 4, WipLimit = 5 },
                    new KanbanColumn { Title = "انجام شد", SortOrder = 5, WipLimit = null },
                ],
            };
            db.KanbanBoards.Add(board);
            await db.SaveChangesAsync(cancellationToken);

            var todo = board.Columns.First(c => c.SortOrder == 2);
            var doing = board.Columns.First(c => c.SortOrder == 3);
            var done = board.Columns.First(c => c.SortOrder == 5);

            db.KanbanTasks.AddRange(
                new KanbanTask
                {
                    BoardId = board.Id,
                    ColumnId = todo.Id,
                    Title = "آماده‌سازی گزارش فروش هفتگی",
                    Description = "جمع‌آوری آمار واحد فروش",
                    AssigneeEmployeeId = sara.Id,
                    OrganizationalUnitId = sales.Id,
                    Priority = TaskPriority.High,
                    DueDateShamsi = "۱۴۰۴/۱۰/۲۰",
                    CreatedByUserId = adminUser.Id,
                },
                new KanbanTask
                {
                    BoardId = board.Id,
                    ColumnId = doing.Id,
                    Title = "بررسی درخواست‌های مرخصی معوق",
                    AssigneeEmployeeId = reza.Id,
                    OrganizationalUnitId = sales.Id,
                    Priority = TaskPriority.Normal,
                    DueDateShamsi = "۱۴۰۴/۱۰/۱۸",
                    CreatedByUserId = adminUser.Id,
                },
                new KanbanTask
                {
                    BoardId = board.Id,
                    ColumnId = done.Id,
                    Title = "نصب به‌روزرسانی شرکت‌یار روی سرور LAN",
                    AssigneeEmployeeId = reza.Id,
                    Priority = TaskPriority.Urgent,
                    DueDateShamsi = "۱۴۰۴/۱۰/۱۰",
                    CreatedByUserId = adminUser.Id,
                });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}