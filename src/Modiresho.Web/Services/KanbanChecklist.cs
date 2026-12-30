using System.Text.Json;

namespace Modiresho.Web.Services;

public sealed class KanbanChecklistItem
{
    public string Text { get; set; } = "";
    public bool Done { get; set; }
}

public static class KanbanChecklist
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static List<KanbanChecklistItem> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<KanbanChecklistItem>>(json, Options) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static string Serialize(IEnumerable<KanbanChecklistItem> items) =>
        JsonSerializer.Serialize(items, Options);
}