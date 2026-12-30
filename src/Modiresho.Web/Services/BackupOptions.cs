namespace Modiresho.Web.Services;

public sealed class BackupOptions
{
    public const string SectionName = "Backup";

    public bool Enabled { get; set; } = true;

    /// <summary>فاصلهٔ بک‌آپ خودکار (ساعت).</summary>
    public int IntervalHours { get; set; } = 24;

    /// <summary>حداکثر تعداد فایل‌های بک‌آپ نگه‌داری‌شده.</summary>
    public int RetentionCount { get; set; } = 14;

    public string Directory { get; set; } = "App_Data/backups";
}