using Microsoft.Extensions.Options;

namespace Modiresho.Web.Services;

public sealed class PeriodicBackupBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<BackupOptions> options,
    ILogger<PeriodicBackupBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        var interval = TimeSpan.FromHours(Math.Max(1, settings.IntervalHours));
        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var backup = scope.ServiceProvider.GetRequiredService<BackupService>();
                await backup.CreateBackupAsync(automatic: true, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Automatic backup failed");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }
}