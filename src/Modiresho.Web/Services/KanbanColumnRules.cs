using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

/// <summary>
/// ستون‌های پایان گردش کار (بازبینی، انجام‌شده) فقط مشاهده — بدون جابه‌جایی و ویرایش.
/// </summary>
public static class KanbanColumnRules
{
    public static bool IsReadOnlyColumn(KanbanColumn column) =>
        column.SortOrder >= 4
        || column.Title.Contains("بازبینی", StringComparison.Ordinal)
        || column.Title.Contains("انجام شد", StringComparison.Ordinal);

    public static bool IsReadOnlyColumnId(IEnumerable<KanbanColumn> columns, int columnId) =>
        columns.FirstOrDefault(c => c.Id == columnId) is { } column && IsReadOnlyColumn(column);

    public static KanbanColumn? FirstWritableColumn(IEnumerable<KanbanColumn> columns) =>
        columns.OrderBy(c => c.SortOrder).FirstOrDefault(c => !IsReadOnlyColumn(c));
}