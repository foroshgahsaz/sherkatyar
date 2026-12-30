using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Auth;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Workspace;

public sealed class WorkspaceService(ModireshoDbContext db, CurrentUserService currentUser)
{
    private static readonly LeaveWorkflowStatus[] PendingStatuses =
    [
        LeaveWorkflowStatus.PendingSupervisor,
        LeaveWorkflowStatus.PendingHr,
        LeaveWorkflowStatus.PendingUnitManager,
        LeaveWorkflowStatus.PendingChiefExecutive,
    ];

    private static readonly IReadOnlyList<WorkspaceFolder> FolderDefinitions =
    [
        new() { Key = "inbox", Title = "صندوق دریافت" },
        new() { Key = "pending", Title = "در انتظار تأیید" },
        new() { Key = "leave", Title = "مرخصی" },
        new() { Key = "petty", Title = "تنخواه" },
        new() { Key = "personnel", Title = "پرسنل" },
        new() { Key = "assets", Title = "اموال" },
        new() { Key = "team", Title = "تقویم تیمی" },
        new() { Key = "tasks", Title = "وظایف (کانبان)" },
        new() { Key = "sent", Title = "موارد ارسال شده" },
        new() { Key = "junk", Title = "رد شده / بایگانی موقت", Count = "[۳]" },
        new() { Key = "drafts", Title = "پیش‌نویس‌ها", Count = "[۱۳]" },
        new() { Key = "trash", Title = "موارد حذف شده" },
        new() { Key = "archive", Title = "بایگانی" },
        new() { Key = "notes", Title = "یادداشت‌ها" },
        new() { Key = "groups", Title = "گروه‌های کاری" },
    ];

    public async Task<IReadOnlyList<WorkspaceFolder>> GetFoldersAsync(CancellationToken cancellationToken = default)
    {
        var pendingLeave = await db.LeaveRequests.CountAsync(r => PendingStatuses.Contains(r.Status), cancellationToken);
        var pendingPetty = await db.PettyCashExpenses.CountAsync(e => PendingStatuses.Contains(e.Status), cancellationToken);
        var pendingCount = pendingLeave + pendingPetty;
        var leaveCount = await db.LeaveRequests.CountAsync(cancellationToken);
        var pettyCount = await db.PettyCashExpenses.CountAsync(cancellationToken);

        var custom = await db.WorkspaceSidebarFolders.AsNoTracking()
            .OrderBy(f => f.SortOrder)
            .ThenBy(f => f.Id)
            .Select(f => new WorkspaceFolder
            {
                Key = CustomFolderKey(f.Id),
                Title = f.Title,
                IsCustom = true,
            })
            .ToListAsync(cancellationToken);

        var result = new List<WorkspaceFolder>();
        foreach (var folder in FolderDefinitions)
        {
            if (folder.Key == "sent" && custom.Count > 0)
            {
                result.AddRange(custom);
            }

            result.Add(folder.Key switch
            {
                "inbox" => folder with { Count = pendingCount > 0 ? pendingCount.ToString() : null },
                "pending" => folder with { Count = pendingCount > 0 ? pendingCount.ToString() : null },
                "leave" => folder with { Count = leaveCount > 0 ? leaveCount.ToString() : null },
                "petty" => folder with { Count = pettyCount > 0 ? pettyCount.ToString() : null },
                _ => folder,
            });
        }

        if (custom.Count > 0 && !result.Any(f => f.IsCustom))
        {
            var sentIndex = result.FindIndex(f => f.Key == "sent");
            if (sentIndex < 0)
            {
                sentIndex = result.Count;
            }

            result.InsertRange(sentIndex, custom);
        }

        return result;
    }

    public async Task<string> CreateSidebarFolderAsync(string title, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not int userId)
        {
            throw new UnauthorizedAccessException("کاربر وارد نشده است.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new InvalidOperationException("نام پوشه الزامی است.");
        }

        var trimmed = title.Trim();
        var maxSort = await db.WorkspaceSidebarFolders.MaxAsync(f => (int?)f.SortOrder, cancellationToken) ?? 0;
        var entity = new WorkspaceSidebarFolder
        {
            Title = trimmed,
            SortOrder = maxSort + 1,
            CreatedByUserId = userId,
        };
        db.WorkspaceSidebarFolders.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return CustomFolderKey(entity.Id);
    }

    public async Task<IReadOnlyList<WorkspaceListRow>> GetRowsAsync(
        string folderKey,
        CancellationToken cancellationToken = default) =>
        folderKey switch
        {
            "personnel" => await GetEmployeeRowsAsync(cancellationToken),
            "assets" => await GetAssetRowsAsync(cancellationToken),
            "team" => await GetTeamCalendarRowsAsync(cancellationToken),
            "petty" => await GetPettyRowsAsync(pendingOnly: false, cancellationToken),
            "sent" => await GetApprovedRowsAsync(cancellationToken),
            "inbox" or "pending" => await GetInboxRowsAsync(folderKey == "pending", cancellationToken),
            "leave" => await GetLeaveRowsAsync(pendingOnly: false, cancellationToken),
            _ when folderKey.StartsWith("custom-", StringComparison.Ordinal) => [],
            _ => SampleSentRows,
        };

    public async Task<LeaveRequest?> GetLeaveAsync(int id, CancellationToken cancellationToken = default) =>
        await db.LeaveRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<PettyCashExpense?> GetPettyExpenseAsync(int id, CancellationToken cancellationToken = default) =>
        await db.PettyCashExpenses.AsNoTracking()
            .Include(e => e.Fund)
            .Include(e => e.Requester)
            .Include(e => e.Lines)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<Employee?> GetEmployeeAsync(int id, CancellationToken cancellationToken = default) =>
        await db.Employees.AsNoTracking()
            .Include(e => e.OrganizationalUnit)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<AssetItem?> GetAssetAsync(int id, CancellationToken cancellationToken = default) =>
        await db.Assets.AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.AssignedEmployee)
            .Include(a => a.OrganizationalUnit)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    private async Task<IReadOnlyList<WorkspaceListRow>> GetInboxRowsAsync(
        bool pendingOnly,
        CancellationToken cancellationToken)
    {
        IQueryable<LeaveRequest> leaveQuery = db.LeaveRequests.AsNoTracking();
        IQueryable<PettyCashExpense> pettyQuery = db.PettyCashExpenses.AsNoTracking()
            .Include(e => e.Fund)
            .Include(e => e.Requester);

        if (pendingOnly)
        {
            leaveQuery = leaveQuery.Where(r => PendingStatuses.Contains(r.Status));
            pettyQuery = pettyQuery.Where(e => PendingStatuses.Contains(e.Status));
        }

        leaveQuery = ScopeLeave(leaveQuery, pendingOnly);
        pettyQuery = ScopePetty(pettyQuery, pendingOnly);

        var leave = await leaveQuery.OrderByDescending(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
        var petty = await pettyQuery.OrderByDescending(e => e.CreatedAtUtc).ToListAsync(cancellationToken);
        return leave.Select(MapLeave).Concat(petty.Select(MapPetty)).ToList();
    }

    private IQueryable<LeaveRequest> ScopeLeave(IQueryable<LeaveRequest> query, bool approvalQueue)
    {
        if (currentUser.IsDeveloperOrAdmin || currentUser.Role == AppRole.ChiefExecutive)
        {
            return query;
        }

        if (approvalQueue && currentUser.Role is AppRole.Supervisor or AppRole.Hr or AppRole.UnitManager)
        {
            return query.Where(r => currentUser.CanApproveWorkflow(r.Status));
        }

        if (!currentUser.SeesCompanyWideLists && currentUser.EmployeeId is int employeeId)
        {
            return query.Where(r => r.EmployeeId == employeeId);
        }

        return query;
    }

    private IQueryable<PettyCashExpense> ScopePetty(IQueryable<PettyCashExpense> query, bool approvalQueue)
    {
        if (currentUser.IsDeveloperOrAdmin || currentUser.Role == AppRole.ChiefExecutive)
        {
            return query;
        }

        if (approvalQueue && currentUser.Role is AppRole.Supervisor or AppRole.Hr or AppRole.UnitManager)
        {
            return query.Where(e => currentUser.CanApproveWorkflow(e.Status));
        }

        if (!currentUser.SeesCompanyWideLists && currentUser.EmployeeId is int employeeId)
        {
            return query.Where(e => e.RequesterEmployeeId == employeeId);
        }

        return query;
    }

    private async Task<IReadOnlyList<WorkspaceListRow>> GetApprovedRowsAsync(CancellationToken cancellationToken)
    {
        var leave = await db.LeaveRequests.AsNoTracking()
            .Where(r => r.Status == LeaveWorkflowStatus.Approved)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var petty = await db.PettyCashExpenses.AsNoTracking()
            .Where(e => e.Status == LeaveWorkflowStatus.Approved)
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return leave.Select(MapLeave).Concat(petty.Select(MapPetty)).ToList();
    }

    private async Task<IReadOnlyList<WorkspaceListRow>> GetLeaveRowsAsync(
        bool pendingOnly,
        CancellationToken cancellationToken)
    {
        var query = db.LeaveRequests.AsNoTracking();
        if (pendingOnly)
        {
            query = query.Where(r => PendingStatuses.Contains(r.Status));
        }

        query = ScopeLeave(query, pendingOnly);
        var items = await query.OrderByDescending(r => r.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Count == 0 ? [] : items.Select(MapLeave).ToList();
    }

    private async Task<IReadOnlyList<WorkspaceListRow>> GetPettyRowsAsync(
        bool pendingOnly,
        CancellationToken cancellationToken)
    {
        IQueryable<PettyCashExpense> query = db.PettyCashExpenses.AsNoTracking()
            .Include(e => e.Fund)
            .Include(e => e.Requester);

        if (pendingOnly)
        {
            query = query.Where(e => PendingStatuses.Contains(e.Status));
        }

        query = ScopePetty(query, pendingOnly);
        var items = await query.OrderByDescending(e => e.CreatedAtUtc).ToListAsync(cancellationToken);
        return items.Count == 0 ? [] : items.Select(MapPetty).ToList();
    }

    private async Task<IReadOnlyList<WorkspaceListRow>> GetEmployeeRowsAsync(CancellationToken cancellationToken)
    {
        IQueryable<Employee> employees = db.Employees.AsNoTracking().Include(e => e.OrganizationalUnit);
        if (!currentUser.SeesCompanyWideLists && currentUser.EmployeeId is int selfId)
        {
            employees = employees.Where(e => e.Id == selfId);
        }

        var items = await employees.OrderBy(e => e.FullName).ToListAsync(cancellationToken);

        return items.Select(e => new WorkspaceListRow
        {
            EntityId = e.Id,
            EntityKind = "personnel",
            Avatar = e.AvatarLetter,
            AvatarColor = e.AvatarColor,
            Sender = e.PersonnelCode,
            Subject = $"{e.FullName} · {e.JobTitle ?? "—"} · واحد {e.OrganizationalUnit?.Name ?? "—"}",
            Date = e.HireDateShamsi,
        }).ToList();
    }

    private async Task<IReadOnlyList<WorkspaceListRow>> GetTeamCalendarRowsAsync(CancellationToken cancellationToken)
    {
        var items = await db.TeamLeaveDays.AsNoTracking()
            .Include(d => d.Employee)
            .OrderByDescending(d => d.DateShamsi)
            .ToListAsync(cancellationToken);

        return items.Select(d => new WorkspaceListRow
        {
            Avatar = d.Employee?.AvatarLetter ?? "م",
            AvatarColor = d.Employee?.AvatarColor ?? "#0078d4",
            Sender = d.Employee?.FullName ?? "—",
            Subject = $"{d.LeaveTypeName} · واحد {d.OrganizationalUnitId}",
            Date = d.DateShamsi,
        }).ToList();
    }

    private async Task<IReadOnlyList<WorkspaceListRow>> GetAssetRowsAsync(CancellationToken cancellationToken)
    {
        var items = await db.Assets.AsNoTracking()
            .Include(a => a.AssignedEmployee)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return items.Select(a => new WorkspaceListRow
        {
            EntityId = a.Id,
            EntityKind = "asset",
            Avatar = a.AssetCode.Length > 0 ? a.AssetCode[..1] : "A",
            AvatarColor = "#d83b01",
            Sender = a.AssetCode,
            Subject = BuildAssetSubject(a),
            Date = a.PurchaseDateShamsi ?? "—",
        }).ToList();
    }

    private static string BuildAssetSubject(AssetItem asset)
    {
        var assignee = asset.AssignedEmployee?.FullName;
        var tail = assignee is not null ? $" — تحویل {assignee}" : "";
        return $"{asset.Name}{tail}";
    }

    private static WorkspaceListRow MapLeave(LeaveRequest request) => new()
    {
        EntityId = request.Id,
        EntityKind = "leave",
        Avatar = request.AvatarLetter,
        AvatarColor = request.AvatarColor,
        Sender = request.EmployeeName,
        Subject = $"{request.LeaveType} · {request.FromDateShamsi} تا {request.ToDateShamsi} · {request.Subject}",
        Date = request.FromDateShamsi,
    };

    private static WorkspaceListRow MapPetty(PettyCashExpense expense)
    {
        var requester = expense.Requester?.FullName ?? expense.Fund?.Name ?? "تنخواه";
        return new WorkspaceListRow
        {
            EntityId = expense.Id,
            EntityKind = "petty",
            Avatar = requester.Length > 0 ? requester[..1] : "ت",
            AvatarColor = "#0078d4",
            Sender = requester,
            Subject = $"تنخواه {expense.Fund?.Name} · {expense.Title} · {expense.TotalAmount:N0} ریال",
            Date = expense.ExpenseDateShamsi,
        };
    }

    private static readonly IReadOnlyList<WorkspaceListRow> SampleSentRows =
    [
        new()
        {
            Avatar = "ب",
            AvatarColor = "#a4262c",
            Sender = "بازرگانی نمونه",
            Subject = "تأیید مرخصی — ارسال به پرسنل",
            Date = "10/02/1404",
        },
        new()
        {
            Avatar = "S",
            AvatarColor = "#8764b8",
            Sender = AppBranding.SystemMailFrom,
            Subject = "خروجی اکسل اموال برای حسابداری",
            Date = "28/08/1403",
        },
    ];

    public string GetFolderTitle(string folderKey) =>
        GetFolderTitleAsync(folderKey).GetAwaiter().GetResult();

    public async Task<string> GetFolderTitleAsync(string folderKey, CancellationToken cancellationToken = default)
    {
        if (TryParseCustomFolderId(folderKey, out var folderId))
        {
            var customTitle = await db.WorkspaceSidebarFolders.AsNoTracking()
                .Where(f => f.Id == folderId)
                .Select(f => f.Title)
                .FirstOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(customTitle))
            {
                return customTitle;
            }
        }

        return FolderDefinitions.FirstOrDefault(f => f.Key == folderKey)?.Title ?? "لیست";
    }

    private static string CustomFolderKey(int id) => $"custom-{id}";

    private static bool TryParseCustomFolderId(string folderKey, out int id)
    {
        id = 0;
        if (!folderKey.StartsWith("custom-", StringComparison.Ordinal))
        {
            return false;
        }

        return int.TryParse(folderKey["custom-".Length..], out id);
    }
}