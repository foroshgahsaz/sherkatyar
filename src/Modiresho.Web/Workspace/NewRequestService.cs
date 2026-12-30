using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Workspace;

public sealed class NewRequestService(ModireshoDbContext db)
{
    public async Task<IReadOnlyList<LeaveTypeDefinition>> GetLeaveTypesAsync(CancellationToken cancellationToken = default) =>
        await db.LeaveTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PettyCashFund>> GetPettyFundsAsync(CancellationToken cancellationToken = default) =>
        await db.PettyCashFunds.AsNoTracking().Include(f => f.Custodian).OrderBy(f => f.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetCategory>> GetAssetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.AssetCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrganizationalUnit>> GetUnitsAsync(CancellationToken cancellationToken = default) =>
        await db.OrganizationalUnits.AsNoTracking().OrderBy(u => u.Name).ToListAsync(cancellationToken);

    public async Task<int> CreateLeaveRequestAsync(
        string employeeName,
        string leaveTypeName,
        string fromShamsi,
        string toShamsi,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var letter = employeeName.Trim().Length > 0 ? employeeName.Trim()[..1] : "؟";
        var request = new LeaveRequest
        {
            EmployeeName = employeeName,
            LeaveType = leaveTypeName,
            FromDateShamsi = fromShamsi,
            ToDateShamsi = toShamsi,
            Subject = string.IsNullOrWhiteSpace(description)
                ? $"درخواست {leaveTypeName} · سرپرست → مدیر واحد → مدیرعامل"
                : description,
            Status = LeaveWorkflowStatus.PendingSupervisor,
            AvatarLetter = letter,
            AvatarColor = "#0078d4",
        };

        db.LeaveRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken);
        return request.Id;
    }

    public async Task<int> CreatePettyCashExpenseAsync(
        int fundId,
        string title,
        string dateShamsi,
        decimal amount,
        string lineDescription,
        CancellationToken cancellationToken = default)
    {
        var expense = new PettyCashExpense
        {
            PettyCashFundId = fundId,
            Title = title,
            ExpenseDateShamsi = dateShamsi,
            TotalAmount = amount,
            Status = LeaveWorkflowStatus.PendingSupervisor,
            Lines =
            [
                new PettyCashExpenseLine
                {
                    Description = lineDescription,
                    Amount = amount,
                    AttachmentNote = "پیوست فاکتور (در فاز بعد آپلود فایل)",
                },
            ],
        };

        db.PettyCashExpenses.Add(expense);
        await db.SaveChangesAsync(cancellationToken);
        return expense.Id;
    }

    public async Task<int> CreateAssetAsync(
        string assetCode,
        string name,
        int? categoryId,
        string? location,
        string? brandModel,
        string? serial,
        string? purchaseDateShamsi,
        decimal? price,
        CancellationToken cancellationToken = default)
    {
        var asset = new AssetItem
        {
            AssetCode = assetCode,
            Name = name,
            CategoryId = categoryId,
            Location = location,
            BrandModel = brandModel,
            SerialNumber = serial,
            PurchaseDateShamsi = purchaseDateShamsi,
            PurchasePrice = price,
            Status = AssetStatus.Active,
        };

        db.Assets.Add(asset);
        await db.SaveChangesAsync(cancellationToken);
        return asset.Id;
    }

    public async Task<int> CreateEmployeeAsync(
        string personnelCode,
        string fullName,
        int? unitId,
        string? jobTitle,
        string hireDateShamsi,
        CancellationToken cancellationToken = default)
    {
        var employee = new Employee
        {
            PersonnelCode = personnelCode,
            FullName = fullName,
            OrganizationalUnitId = unitId,
            JobTitle = jobTitle,
            HireDateShamsi = hireDateShamsi,
            AvatarLetter = fullName.Trim().Length > 0 ? fullName.Trim()[..1] : "؟",
        };

        db.Employees.Add(employee);
        await db.SaveChangesAsync(cancellationToken);
        return employee.Id;
    }
}