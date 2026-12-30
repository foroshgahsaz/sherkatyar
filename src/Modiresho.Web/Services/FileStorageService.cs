using Microsoft.EntityFrameworkCore;
using Modiresho.Web.Data;
using Modiresho.Web.Data.Entities;

namespace Modiresho.Web.Services;

public sealed class FileStorageService(ModireshoDbContext db, IWebHostEnvironment environment)
{
    private string UploadRoot => Path.Combine(environment.ContentRootPath, "App_Data", "uploads");

    public async Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string? contentType,
        int? uploadedByUserId,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(UploadRoot);
        var safeName = Path.GetFileName(fileName);
        var storedName = $"{Guid.NewGuid():N}_{safeName}";
        var relative = Path.Combine("App_Data", "uploads", storedName).Replace('\\', '/');
        var fullPath = Path.Combine(UploadRoot, storedName);

        await using (var fs = File.Create(fullPath))
        {
            await content.CopyToAsync(fs, cancellationToken);
        }

        var info = new FileInfo(fullPath);
        var entity = new StoredFile
        {
            OriginalFileName = safeName,
            RelativePath = relative,
            ContentType = contentType,
            SizeBytes = info.Length,
            UploadedByUserId = uploadedByUserId,
        };

        db.StoredFiles.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task<(Stream Stream, string FileName, string? ContentType)?> OpenAsync(int fileId, CancellationToken cancellationToken = default)
    {
        var file = await db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId, cancellationToken);
        if (file is null)
        {
            return null;
        }

        var fullPath = Path.Combine(environment.ContentRootPath, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(fullPath))
        {
            return null;
        }

        var stream = File.OpenRead(fullPath);
        return (stream, file.OriginalFileName, file.ContentType);
    }
}