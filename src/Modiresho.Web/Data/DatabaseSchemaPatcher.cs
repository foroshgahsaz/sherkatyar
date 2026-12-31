using Microsoft.EntityFrameworkCore;

namespace Modiresho.Web.Data;

public static class DatabaseSchemaPatcher
{
    public static async Task ApplyAsync(ModireshoDbContext db, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsSqlServer())
        {
            await EnsureColumnAsync(db, "kanban_tasks", "WorkReport", "NVARCHAR(MAX)", cancellationToken);
            await EnsureColumnAsync(db, "kanban_tasks", "ChecklistJson", "NVARCHAR(MAX)", cancellationToken);
            await EnsureColumnAsync(db, "kanban_tasks", "WorkReportLogJson", "NVARCHAR(MAX)", cancellationToken);
            return;
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS kanban_task_attachments (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                KanbanTaskId INTEGER NOT NULL,
                StoredFileId INTEGER NOT NULL,
                CreatedAtUtc TEXT NOT NULL
            );
            """,
            cancellationToken);

        await EnsureColumnAsync(db, "kanban_tasks", "WorkReport", "TEXT", cancellationToken);
        await EnsureColumnAsync(db, "kanban_tasks", "ChecklistJson", "TEXT", cancellationToken);
        await EnsureColumnAsync(db, "kanban_tasks", "WorkReportLogJson", "TEXT", cancellationToken);

        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS workspace_sidebar_folders (
                Id INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                Title TEXT NOT NULL,
                SortOrder INTEGER NOT NULL,
                CreatedByUserId INTEGER NOT NULL,
                CreatedAtUtc TEXT NOT NULL
            );
            """,
            cancellationToken);

        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
            await db.Database.ExecuteSqlRawAsync("PRAGMA busy_timeout=5000;", cancellationToken);
        }
    }

    private static async Task EnsureColumnAsync(
        ModireshoDbContext db,
        string table,
        string column,
        string sqlType,
        CancellationToken cancellationToken)
    {
        var exists = await ColumnExistsAsync(db, table, column, cancellationToken);
        if (exists)
        {
            return;
        }

        var alterSql = db.Database.IsSqlServer()
            ? $"ALTER TABLE {table} ADD {column} {sqlType};"
            : $"ALTER TABLE {table} ADD COLUMN {column} {sqlType};";
        await db.Database.ExecuteSqlRawAsync(alterSql, cancellationToken);
    }

    private static async Task<bool> ColumnExistsAsync(
        ModireshoDbContext db,
        string table,
        string column,
        CancellationToken cancellationToken)
    {
        if (db.Database.IsSqlServer())
        {
            var connection = db.Database.GetDbConnection();
            var shouldClose = connection.State != System.Data.ConnectionState.Open;
            if (shouldClose)
            {
                await connection.OpenAsync(cancellationToken);
            }

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = """
                    SELECT COUNT(*)
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME = @table AND COLUMN_NAME = @column
                    """;
                var tableParam = command.CreateParameter();
                tableParam.ParameterName = "@table";
                tableParam.Value = table;
                command.Parameters.Add(tableParam);
                var columnParam = command.CreateParameter();
                columnParam.ParameterName = "@column";
                columnParam.Value = column;
                command.Parameters.Add(columnParam);
                var result = await command.ExecuteScalarAsync(cancellationToken);
                return Convert.ToInt32(result) > 0;
            }
            finally
            {
                if (shouldClose)
                {
                    await connection.CloseAsync();
                }
            }
        }

        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(cancellationToken);
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info({table});";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var name = reader.GetString(1);
                if (string.Equals(name, column, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        finally
        {
            await connection.CloseAsync();
        }

        return false;
    }
}