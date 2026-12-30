using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Auth;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class KanbanService(ModireshoDbContext db, CurrentUserService currentUser)
{
    public async Task<KanbanBoard?> GetDefaultBoardAsync(CancellationToken cancellationToken = default) =>
        await db.KanbanBoards
            .AsNoTracking()
            .Include(b => b.Columns.OrderBy(c => c.SortOrder))
            .FirstOrDefaultAsync(b => b.IsDefault, cancellationToken);

    public async Task<IReadOnlyList<KanbanTask>> GetTasksAsync(int boardId, CancellationToken cancellationToken = default)
    {
        var query = db.KanbanTasks.AsNoTracking()
            .Include(t => t.Assignee)
            .Include(t => t.Column)
            .Where(t => t.BoardId == boardId);

        query = ApplyTaskScope(query);

        return await query.OrderBy(t => t.Priority).ThenByDescending(t => t.UpdatedAtUtc).ToListAsync(cancellationToken);
    }

    public async Task<int> CreateTaskAsync(
        int boardId,
        int columnId,
        string title,
        string? description,
        int? assigneeEmployeeId,
        TaskPriority priority,
        string? dueDateShamsi,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not int userId)
        {
            throw new InvalidOperationException("کاربر وارد نشده است.");
        }

        int? unitId = null;
        if (assigneeEmployeeId is int employeeId)
        {
            unitId = await db.Employees.Where(e => e.Id == employeeId).Select(e => e.OrganizationalUnitId).FirstOrDefaultAsync(cancellationToken);
        }

        var task = new KanbanTask
        {
            BoardId = boardId,
            ColumnId = columnId,
            Title = title,
            Description = description,
            AssigneeEmployeeId = assigneeEmployeeId,
            OrganizationalUnitId = unitId,
            Priority = priority,
            DueDateShamsi = dueDateShamsi,
            CreatedByUserId = userId,
        };

        db.KanbanTasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);
        return task.Id;
    }

    public async Task MoveTaskAsync(int taskId, int targetColumnId, CancellationToken cancellationToken = default)
    {
        var task = await db.KanbanTasks.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken)
            ?? throw new InvalidOperationException("وظیفه یافت نشد.");

        if (!CanEditTask(task))
        {
            throw new UnauthorizedAccessException("اجازه جابه‌جایی این کارت را ندارید.");
        }

        task.ColumnId = targetColumnId;
        task.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateTaskAsync(KanbanTask model, CancellationToken cancellationToken = default)
    {
        var task = await db.KanbanTasks.FirstOrDefaultAsync(t => t.Id == model.Id, cancellationToken)
            ?? throw new InvalidOperationException("وظیفه یافت نشد.");

        if (!CanEditTask(task))
        {
            throw new UnauthorizedAccessException("اجازه ویرایش این کارت را ندارید.");
        }

        task.Title = model.Title;
        task.Description = model.Description;
        task.AssigneeEmployeeId = model.AssigneeEmployeeId;
        task.ColumnId = model.ColumnId;
        task.Priority = model.Priority;
        task.DueDateShamsi = model.DueDateShamsi;
        task.Tags = model.Tags;
        task.WorkReport = model.WorkReport;
        task.ChecklistJson = model.ChecklistJson;
        task.WorkReportLogJson = model.WorkReportLogJson;
        task.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<KanbanTaskAttachment>> GetAttachmentsAsync(int taskId, CancellationToken cancellationToken = default) =>
        await db.KanbanTaskAttachments.AsNoTracking()
            .Include(a => a.StoredFile)
            .Where(a => a.KanbanTaskId == taskId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task AddAttachmentAsync(int taskId, int storedFileId, CancellationToken cancellationToken = default)
    {
        var task = await db.KanbanTasks.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken)
            ?? throw new InvalidOperationException("وظیفه یافت نشد.");

        if (!CanEditTask(task))
        {
            throw new UnauthorizedAccessException("اجازه افزودن پیوست را ندارید.");
        }

        db.KanbanTaskAttachments.Add(new KanbanTaskAttachment
        {
            KanbanTaskId = taskId,
            StoredFileId = storedFileId,
        });

        task.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<KanbanTask> ApplyTaskScope(IQueryable<KanbanTask> query)
    {
        if (currentUser.SeesCompanyWideLists || currentUser.IsDeveloperOrAdmin)
        {
            return query;
        }

        if (currentUser.EmployeeId is int employeeId)
        {
            return query.Where(t =>
                t.AssigneeEmployeeId == employeeId
                    || t.CreatedByUserId == (currentUser.UserId ?? 0));
        }

        return query.Where(_ => false);
    }

    private bool CanEditTask(KanbanTask task)
    {
        if (currentUser.IsDeveloperOrAdmin || currentUser.CanManageKanbanBoard)
        {
            return true;
        }

        if (currentUser.UserId == task.CreatedByUserId)
        {
            return true;
        }

        return currentUser.EmployeeId is int employeeId && task.AssigneeEmployeeId == employeeId;
    }
}