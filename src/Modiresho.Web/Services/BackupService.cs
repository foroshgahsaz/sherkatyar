using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Modiresho.Web;
using Modiresho.Web.Data;

namespace Modiresho.Web.Services;

public sealed partial class BackupService(
    IOptions<BackupOptions> options,
    IWebHostEnvironment environment,
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<BackupService> logger)
{
    private static readonly SemaphoreSlim BackupLock = new(1, 1);
    private static readonly Regex SafeBackupName = SafeBackupFileNameRegex();

    private BackupOptions Settings => options.Value;

    public string BackupRoot => Path.Combine(
        environment.ContentRootPath,
        Settings.Directory.Replace('/', Path.DirectorySeparatorChar));

    private string DatabasePath => ResolveDatabasePath();

    private string UploadsRoot => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    public IReadOnlyList<BackupInfo> ListBackups()
    {
        Directory.CreateDirectory(BackupRoot);
        return Directory.EnumerateFiles(BackupRoot, "*.zip")
            .Select(path => new FileInfo(path))
            .Where(f => SafeBackupName.IsMatch(f.Name))
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Select(f => new BackupInfo(f.Name, f.Length, f.LastWriteTimeUtc))
            .ToList();
    }

    public async Task<BackupInfo> CreateBackupAsync(bool automatic = false, CancellationToken cancellationToken = default)
    {
        await BackupLock.WaitAsync(cancellationToken);
        try
        {
            return await CreateBackupCoreAsync(automatic, cancellationToken);
        }
        finally
        {
            BackupLock.Release();
        }
    }

    private async Task<BackupInfo> CreateBackupCoreAsync(bool automatic, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(BackupRoot);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var fileName = automatic
            ? $"{AppBranding.BackupFilePrefix}-auto-{stamp}.zip"
            : $"{AppBranding.BackupFilePrefix}-{stamp}.zip";
        var zipPath = Path.Combine(BackupRoot, fileName);

        var workDir = Path.Combine(Path.GetTempPath(), "sherkatyar-backup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);

        try
        {
            var dbTarget = Path.Combine(workDir, "modiresho.db");
            await SnapshotDatabaseAsync(dbTarget, cancellationToken);

            var uploadsTarget = Path.Combine(workDir, "uploads");
            if (Directory.Exists(UploadsRoot))
            {
                CopyDirectory(UploadsRoot, uploadsTarget);
            }
            else
            {
                Directory.CreateDirectory(uploadsTarget);
            }

            if (File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            ZipFile.CreateFromDirectory(workDir, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
            await PruneOldBackupsAsync(cancellationToken);

            var info = new FileInfo(zipPath);
            logger.LogInformation("Backup created: {FileName} ({Bytes} bytes)", fileName, info.Length);
            return new BackupInfo(fileName, info.Length, info.LastWriteTimeUtc);
        }
        finally
        {
            if (Directory.Exists(workDir))
            {
                Directory.Delete(workDir, recursive: true);
            }
        }
    }

    public async Task<(bool Success, string Message)> RestoreAsync(Stream zipStream, CancellationToken cancellationToken = default)
    {
        var workDir = Path.Combine(Path.GetTempPath(), "sherkatyar-restore-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);

        try
        {
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name))
                    {
                        continue;
                    }

                    var relative = entry.FullName.Replace('\\', '/');
                    if (relative.Contains("..", StringComparison.Ordinal))
                    {
                        return (false, "فایل بک‌آپ نامعتبر است.");
                    }

                    var dest = Path.Combine(workDir, relative.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    await using var entryStream = entry.Open();
                    await using var destStream = File.Create(dest);
                    await entryStream.CopyToAsync(destStream, cancellationToken);
                }
            }

            var dbSource = Path.Combine(workDir, "modiresho.db");
            if (!File.Exists(dbSource))
            {
                return (false, "در بک‌آپ پایگاه داده (modiresho.db) یافت نشد.");
            }

            await using (var scope = scopeFactory.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ModireshoDbContext>();
                await db.Database.CloseConnectionAsync();
            }

            SqliteConnection.ClearAllPools();

            var dbDir = Path.GetDirectoryName(DatabasePath)!;
            Directory.CreateDirectory(dbDir);
            File.Copy(dbSource, DatabasePath, overwrite: true);

            var uploadsSource = Path.Combine(workDir, "uploads");
            if (Directory.Exists(uploadsSource))
            {
                if (Directory.Exists(UploadsRoot))
                {
                    Directory.Delete(UploadsRoot, recursive: true);
                }

                CopyDirectory(uploadsSource, UploadsRoot);
            }

            return (true, "بازیابی انجام شد. در صورت ناهماهنگی داده، یک بار سرویس را ری‌استارت کنید.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Backup restore failed");
            return (false, "بازیابی ناموفق بود: " + ex.Message);
        }
        finally
        {
            if (Directory.Exists(workDir))
            {
                Directory.Delete(workDir, recursive: true);
            }
        }
    }

    public FileStream OpenBackupForDownload(string fileName)
    {
        if (!SafeBackupName.IsMatch(fileName))
        {
            throw new InvalidOperationException("Invalid backup file name.");
        }

        var path = Path.Combine(BackupRoot, fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException();
        }

        return File.OpenRead(path);
    }

    private async Task SnapshotDatabaseAsync(string targetPath, CancellationToken cancellationToken)
    {
        var dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (!File.Exists(DatabasePath))
        {
            throw new FileNotFoundException("Database file not found.", DatabasePath);
        }

        if (File.Exists(targetPath))
        {
            File.Delete(targetPath);
        }

        Exception? lastError = null;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ModireshoDbContext>();
                var connection = db.Database.GetDbConnection();
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync(cancellationToken);
                }

                await using var dest = new SqliteConnection($"Data Source={targetPath}");
                await dest.OpenAsync(cancellationToken);
                ((SqliteConnection)connection).BackupDatabase(dest);
                return;
            }
            catch (IOException ex)
            {
                lastError = ex;
                SqliteConnection.ClearAllPools();
                await Task.Delay(150 * (attempt + 1), cancellationToken);
            }
        }

        throw lastError ?? new IOException("Database snapshot failed.");
    }

    private string ResolveDatabasePath()
    {
        var connectionString = configuration.GetConnectionString("Modiresho") ?? "Data Source=modiresho.db";
        var builder = new SqliteConnectionStringBuilder(connectionString);
        var path = builder.DataSource;
        return Path.IsPathRooted(path)
            ? path
            : Path.Combine(environment.ContentRootPath, path);
    }

    private async Task PruneOldBackupsAsync(CancellationToken cancellationToken)
    {
        var files = ListBackups();
        if (files.Count <= Settings.RetentionCount)
        {
            return;
        }

        foreach (var old in files.Skip(Settings.RetentionCount))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = Path.Combine(BackupRoot, old.FileName);
            File.Delete(path);
            logger.LogInformation("Deleted old backup {FileName}", old.FileName);
        }

        await Task.CompletedTask;
    }

    private static void CopyDirectory(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (var file in Directory.EnumerateFiles(source))
        {
            File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
        }

        foreach (var dir in Directory.EnumerateDirectories(source))
        {
            CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
        }
    }

    [GeneratedRegex(@"^(?:modiresho|sherkatyar)-backup(?:-auto)?-\d{8}-\d{6}\.zip$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeBackupFileNameRegex();
}

public sealed record BackupInfo(string FileName, long SizeBytes, DateTime CreatedUtc);