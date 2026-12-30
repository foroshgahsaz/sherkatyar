using Modiresho.Web.Auth;

namespace Modiresho.Web.Services;

internal static class BackupEndpoints
{
    public static void MapBackupEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin/backup").RequireAuthorization();

        group.MapGet("/list", (HttpContext http, BackupService backup) =>
        {
            if (!AdminManagementAuthorization.IsAdminManager(http.User))
            {
                return Results.Forbid();
            }

            return Results.Ok(backup.ListBackups());
        });

        group.MapPost("/create", async (HttpContext http, BackupService backup, CancellationToken ct) =>
        {
            if (!AdminManagementAuthorization.IsAdminManager(http.User))
            {
                return Results.Forbid();
            }

            var info = await backup.CreateBackupAsync(automatic: false, ct);
            return Results.Ok(info);
        });

        group.MapGet("/download/{fileName}", (HttpContext http, string fileName, BackupService backup) =>
        {
            if (!AdminManagementAuthorization.IsAdminManager(http.User))
            {
                return Results.Forbid();
            }

            try
            {
                var stream = backup.OpenBackupForDownload(fileName);
                return Results.File(stream, "application/zip", fileName);
            }
            catch (FileNotFoundException)
            {
                return Results.NotFound();
            }
            catch (InvalidOperationException)
            {
                return Results.BadRequest();
            }
        });

        group.MapPost("/restore", async (HttpContext http, BackupService backup, IFormFile file, CancellationToken ct) =>
        {
            if (!AdminManagementAuthorization.IsAdminManager(http.User))
            {
                return Results.Forbid();
            }

            if (file.Length == 0)
            {
                return Results.BadRequest(new { message = "فایل خالی است." });
            }

            await using var stream = file.OpenReadStream();
            var (success, message) = await backup.RestoreAsync(stream, ct);
            return success ? Results.Ok(new { message }) : Results.BadRequest(new { message });
        }).DisableAntiforgery();
    }
}