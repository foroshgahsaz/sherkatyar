using System.Data;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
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
    private const string ManifestFileName = "backup-manifest.json";
    private const string SqliteDatabaseFileName = "modiresho.db";
    private const string SqlServerBackupFileName = "modiresho.bak";

    private static readonly SemaphoreSlim BackupLock = new(1, 1);
    private static readonly Regex SafeBackupName = SafeBackupFileNameRegex();

    private static readonly JsonSerializerOptions ManifestJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private BackupOptions Settings => options.Value;

    private bool UseSqlServer =>
        string.Equals(configuration["Database:Provider"], "SqlServer", StringComparison.OrdinalIgnoreCase);

    public string BackupRoot => Path.Combine(
        environment.ContentRootPath,
        Settings.Directory.Replace('/', Path.DirectorySeparatorChar));

    private string UploadsRoot => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    public string DatabaseProviderLabel => UseSqlServer ? "SQL Server" : "SQLite";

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
            var databaseFileName = UseSqlServer ? SqlServerBackupFileName : SqliteDatabaseFileName;
            var dbTarget = Path.Combine(workDir, databaseFileName);
            await SnapshotDatabaseAsync(dbTarget, cancellationToken);

            var manifest = new BackupArchiveManifest
            {
                DatabaseProvider = UseSqlServer ? "SqlServer" : "Sqlite",
                DatabaseFileName = databaseFileName,
            };
            await File.WriteAllTextAsync(
                Path.Combine(workDir, ManifestFileName),
                JsonSerializer.Serialize(manifest, ManifestJson),
                cancellationToken);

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
            logger.LogInformation(
                "Backup created ({Provider}): {FileName} ({Bytes} bytes)",
                manifest.DatabaseProvider,
                fileName,
                info.Length);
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

            var manifestPath = Path.Combine(workDir, ManifestFileName);
            var manifest = File.Exists(manifestPath)
                ? JsonSerializer.Deserialize<BackupArchiveManifest>(await File.ReadAllTextAsync(manifestPath, cancellationToken), ManifestJson)
                : null;

            var isSqlBackup = manifest?.DatabaseProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase) == true
                || File.Exists(Path.Combine(workDir, SqlServerBackupFileName));

            if (isSqlBackup)
            {
                if (!UseSqlServer)
                {
                    return (false, "این بک‌آپ برای SQL Server است؛ در appsettings، Provider را SqlServer تنظیم کنید.");
                }

                var bakSource = Path.Combine(workDir, manifest?.DatabaseFileName ?? SqlServerBackupFileName);
                if (!File.Exists(bakSource))
                {
                    return (false, "فایل .bak در بک‌آپ یافت نشد.");
                }

                await RestoreSqlServerAsync(bakSource, cancellationToken);
            }
            else
            {
                if (UseSqlServer)
                {
                    return (false, "بک‌آپ SQLite روی سرور SQL Server قابل بازیابی نیست.");
                }

                var dbSource = Path.Combine(workDir, manifest?.DatabaseFileName ?? SqliteDatabaseFileName);
                if (!File.Exists(dbSource))
                {
                    return (false, "در بک‌آپ پایگاه داده (modiresho.db) یافت نشد.");
                }

                await RestoreSqliteAsync(dbSource, cancellationToken);
            }

            var uploadsSource = Path.Combine(workDir, "uploads");
            if (Directory.Exists(uploadsSource))
            {
                if (Directory.Exists(UploadsRoot))
                {
                    Directory.Delete(UploadsRoot, recursive: true);
                }

                CopyDirectory(uploadsSource, UploadsRoot);
            }

            return (true, "بازیابی انجام شد. سرویس شرکت‌یار را یک بار ری‌استارت کنید.");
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
        if (UseSqlServer)
        {
            await SnapshotSqlServerAsync(targetPath, cancellationToken);
            return;
        }

        await SnapshotSqliteAsync(targetPath, cancellationToken);
    }

    private async Task SnapshotSqliteAsync(string targetPath, CancellationToken cancellationToken)
    {
        var databasePath = ResolveSqliteDatabasePath();
        var dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (!File.Exists(databasePath))
        {
            throw new FileNotFoundException("Database file not found.", databasePath);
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
                if (connection.State != ConnectionState.Open)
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

    private async Task SnapshotSqlServerAsync(string bakPath, CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Modiresho")
            ?? throw new InvalidOperationException("Connection string Modiresho is missing.");

        var builder = new SqlConnectionStringBuilder(connectionString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("SQL Server connection string must include a database name.");
        }

        var dir = Path.GetDirectoryName(bakPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (File.Exists(bakPath))
        {
            File.Delete(bakPath);
        }

        var escapedPath = bakPath.Replace("'", "''", StringComparison.Ordinal);
        var sql = $"""
            BACKUP DATABASE [{databaseName}] TO DISK = N'{escapedPath}'
            WITH FORMAT, INIT, COPY_ONLY, NAME = N'Sherkatyar-Backup', SKIP, NOREWIND, NOUNLOAD, STATS = 5;
            """;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 600 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task RestoreSqliteAsync(string dbSource, CancellationToken cancellationToken)
    {
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ModireshoDbContext>();
            await db.Database.CloseConnectionAsync();
        }

        SqliteConnection.ClearAllPools();

        var databasePath = ResolveSqliteDatabasePath();
        var dbDir = Path.GetDirectoryName(databasePath)!;
        Directory.CreateDirectory(dbDir);
        File.Copy(dbSource, databasePath, overwrite: true);
        await Task.CompletedTask;
    }

    private async Task RestoreSqlServerAsync(string bakSource, CancellationToken cancellationToken)
    {
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ModireshoDbContext>();
            await db.Database.CloseConnectionAsync();
        }

        SqlConnection.ClearAllPools();

        var connectionString = configuration.GetConnectionString("Modiresho")
            ?? throw new InvalidOperationException("Connection string Modiresho is missing.");

        var builder = new SqlConnectionStringBuilder(connectionString);
        var databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("SQL Server connection string must include a database name.");
        }

        builder.InitialCatalog = "master";
        var escapedBak = bakSource.Replace("'", "''", StringComparison.Ordinal);

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await ExecuteSqlServerCommandAsync(
            connection,
            $"ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;",
            cancellationToken);

        try
        {
            await ExecuteSqlServerCommandAsync(
                connection,
                $"""
                RESTORE DATABASE [{databaseName}] FROM DISK = N'{escapedBak}'
                WITH REPLACE, RECOVERY, STATS = 5;
                """,
                cancellationToken);
        }
        finally
        {
            await ExecuteSqlServerCommandAsync(
                connection,
                $"ALTER DATABASE [{databaseName}] SET MULTI_USER;",
                cancellationToken);
        }
    }

    private static async Task ExecuteSqlServerCommandAsync(
        SqlConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 600 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private string ResolveSqliteDatabasePath()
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

internal sealed class BackupArchiveManifest
{
    public string DatabaseProvider { get; init; } = "Sqlite";

    public string DatabaseFileName { get; init; } = "modiresho.db";
}