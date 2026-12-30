using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Workspace;

public sealed record PettyCashLineInput(string Description, decimal Amount, string? CostCenter, string? ProjectCode, int? StoredFileId);

public sealed class NewRequestService(ModireshoDbContext db)
{
    public async Task<IReadOnlyList<Employee>> GetEmployeesAsync(CancellationToken cancellationToken = default) =>
        await db.Employees.AsNoTracking().Where(e => e.IsActive).OrderBy(e => e.FullName).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveTypeDefinition>> GetLeaveTypesAsync(CancellationToken cancellationToken = default) =>
        await db.LeaveTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PettyCashFund>> GetPettyFundsAsync(CancellationToken cancellationToken = default) =>
        await db.PettyCashFunds.AsNoTracking().Include(f => f.Custodian).OrderBy(f => f.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AssetCategory>> GetAssetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.AssetCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrganizationalUnit>> GetUnitsAsync(CancellationToken cancellationToken = default) =>
        await db.OrganizationalUnits.AsNoTracking().OrderBy(u => u.Name).ToListAsync(cancellationToken);

    public async Task<int> CreateLeaveRequestAsync(
        int? employeeId,
        string employeeName,
        int leaveTypeId,
        string leaveTypeName,
        string fromShamsi,
        string toShamsi,
        decimal dayCount,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var letter = employeeName.Trim().Length > 0 ? employeeName.Trim()[..1] : "؟";
        var request = new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveTypeId = leaveTypeId,
            EmployeeName = employeeName,
            LeaveType = leaveTypeName,
            FromDateShamsi = fromShamsi,
            ToDateShamsi = toShamsi,
            DayCount = dayCount,
            Subject = string.IsNullOrWhiteSpace(description)
                ? $"درخواست {leaveTypeName} · مسیر تأیید کامل"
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
        int? requesterEmployeeId,
        string title,
        string dateShamsi,
        string? projectCode,
        string? costCenter,
        IReadOnlyList<PettyCashLineInput> lines,
        CancellationToken cancellationToken = default)
    {
        var total = lines.Sum(l => l.Amount);
        var expense = new PettyCashExpense
        {
            PettyCashFundId = fundId,
            RequesterEmployeeId = requesterEmployeeId,
            Title = title,
            ExpenseDateShamsi = dateShamsi,
            TotalAmount = total,
            ProjectCode = projectCode,
            CostCenter = costCenter,
            Status = LeaveWorkflowStatus.PendingSupervisor,
            Lines = lines.Select(l => new PettyCashExpenseLine
            {
                Description = l.Description,
                Amount = l.Amount,
                CostCenter = l.CostCenter,
                ProjectCode = l.ProjectCode,
                StoredFileId = l.StoredFileId,
            }).ToList(),
        };

        db.PettyCashExpenses.Add(expense);
        await db.SaveChangesAsync(cancellationToken);
        return expense.Id;
    }

    public async Task<int> CreateAssetAsync(
        string assetCode,
        string name,
        int? categoryId,
        int? unitId,
        string? location,
        string? brandModel,
        string? serial,
        string? purchaseDateShamsi,
        decimal? price,
        string? supplier,
        string? invoiceNumber,
        CancellationToken cancellationToken = default)
    {
        var asset = new AssetItem
        {
            AssetCode = assetCode,
            Name = name,
            CategoryId = categoryId,
            OrganizationalUnitId = unitId,
            Location = location,
            BrandModel = brandModel,
            SerialNumber = serial,
            PurchaseDateShamsi = purchaseDateShamsi,
            PurchasePrice = price,
            Supplier = supplier,
            InvoiceNumber = invoiceNumber,
            Status = AssetStatus.Active,
            DepreciationMethod = DepreciationMethod.StraightLine,
            AnnualDepreciationRatePercent = 20,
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
        string? phone,
        string? emergencyContact,
        CancellationToken cancellationToken = default)
    {
        var employee = new Employee
        {
            PersonnelCode = personnelCode,
            FullName = fullName,
            OrganizationalUnitId = unitId,
            JobTitle = jobTitle,
            HireDateShamsi = hireDateShamsi,
            Phone = phone,
            EmergencyContact = emergencyContact,
            AvatarLetter = fullName.Trim().Length > 0 ? fullName.Trim()[..1] : "؟",
        };

        db.Employees.Add(employee);
        await db.SaveChangesAsync(cancellationToken);
        return employee.Id;
    }
}