namespace Modiresho.Web.Data.Entities;

public enum TaskPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3,
}

public sealed class KanbanTask
{
    public int Id { get; set; }

    public int BoardId { get; set; }

    public KanbanBoard? Board { get; set; }

    public int ColumnId { get; set; }

    public KanbanColumn? Column { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public int? AssigneeEmployeeId { get; set; }

    public Employee? Assignee { get; set; }

    public int CreatedByUserId { get; set; }

    public AppUser? CreatedByUser { get; set; }

    public int? OrganizationalUnitId { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    public string? DueDateShamsi { get; set; }

    public string? Tags { get; set; }

    /// <summary>گزارش انجام‌دهنده از کار انجام‌شده.</summary>
    public string? WorkReport { get; set; }

    /// <summary>JSON آرایهٔ آیتم‌های چک‌لیست: [{ "text": "...", "done": true }]</summary>
    public string? ChecklistJson { get; set; }

  /// <summary>JSON آرایه گزارش‌ها: [{ "text", "atUtc", "author" }]</summary>
    public string? WorkReportLogJson { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}