using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Auth;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class AdminManagementService(ModireshoDbContext db)
{
    public async Task<IReadOnlyList<LeaveTypeDefinition>> ListLeaveTypesAsync(CancellationToken cancellationToken = default) =>
        await db.LeaveTypes.OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public async Task UpsertLeaveTypeAsync(LeaveTypeDefinition model, CancellationToken cancellationToken = default)
    {
        if (model.Id == 0)
        {
            db.LeaveTypes.Add(model);
        }
        else
        {
            db.LeaveTypes.Update(model);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AppUser>> ListUsersAsync(CancellationToken cancellationToken = default) =>
        await db.Users.AsNoTracking()
            .Include(u => u.Employee)
            .OrderBy(u => u.Username)
            .ToListAsync(cancellationToken);

    public async Task UpsertUserAsync(AppUser user, string? plainPassword, CancellationToken cancellationToken = default)
    {
        if (user.Id == 0)
        {
            user.PasswordHash = PasswordHasher.Hash(plainPassword ?? "modiresho123");
            db.Users.Add(user);
        }
        else
        {
            var existing = await db.Users.FirstAsync(u => u.Id == user.Id, cancellationToken);
            existing.DisplayName = user.DisplayName;
            existing.Role = user.Role;
            existing.EmployeeId = user.EmployeeId;
            existing.IsActive = user.IsActive;
            if (!string.IsNullOrWhiteSpace(plainPassword))
            {
                existing.PasswordHash = PasswordHasher.Hash(plainPassword);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetLeaveQuotaAsync(int employeeId, int leaveTypeId, string yearShamsi, decimal quota, CancellationToken cancellationToken = default)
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
                QuotaDays = quota,
                UsedDays = 0,
            };
            db.LeaveBalances.Add(balance);
        }
        else
        {
            balance.QuotaDays = quota;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddContractAsync(EmploymentContract contract, CancellationToken cancellationToken = default)
    {
        db.EmploymentContracts.Add(contract);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AssetCategory>> ListAssetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.AssetCategories.OrderBy(c => c.Name).AsNoTracking().ToListAsync(cancellationToken);

    public async Task UpsertAssetCategoryAsync(AssetCategory model, CancellationToken cancellationToken = default)
    {
        if (model.Id == 0)
        {
            db.AssetCategories.Add(model);
        }
        else
        {
            db.AssetCategories.Update(model);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CreateAssetManualAsync(AssetItem asset, CancellationToken cancellationToken = default)
    {
        if (await db.Assets.AnyAsync(a => a.AssetCode == asset.AssetCode, cancellationToken))
        {
            throw new InvalidOperationException("کد اموال تکراری است.");
        }

        db.Assets.Add(asset);
        await db.SaveChangesAsync(cancellationToken);
        return asset.Id;
    }

    public async Task AddEmployeeDocumentAsync(EmployeeDocument document, CancellationToken cancellationToken = default)
    {
        db.EmployeeDocuments.Add(document);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrganizationalUnit>> ListOrganizationalUnitsAsync(CancellationToken cancellationToken = default) =>
        await db.OrganizationalUnits.OrderBy(u => u.Name).AsNoTracking().ToListAsync(cancellationToken);

    public async Task UpsertOrganizationalUnitAsync(OrganizationalUnit model, CancellationToken cancellationToken = default)
    {
        if (model.Id == 0)
        {
            db.OrganizationalUnits.Add(model);
        }
        else
        {
            db.OrganizationalUnits.Update(model);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}