using System.Text.Json;

namespace Modiresho.Web.Services;

public sealed class KanbanReportEntry
{
    public string Text { get; set; } = "";
    public DateTime AtUtc { get; set; }
    public string Author { get; set; } = "";
}

public static class KanbanReportLog
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static List<KanbanReportEntry> Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<KanbanReportEntry>>(json, Options) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public static string Serialize(IEnumerable<KanbanReportEntry> entries) =>
        JsonSerializer.Serialize(entries, Options);
}