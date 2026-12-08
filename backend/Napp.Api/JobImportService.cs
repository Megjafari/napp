namespace Napp.Api;

public class JobImportService(IServiceScopeFactory scopes, ILogger<JobImportService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));

        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<JobImporter>().ImportAsync(stoppingToken);
                logger.LogInformation("Imported {Count} new jobs", count);
                await scope.ServiceProvider.GetRequiredService<TelegramNotifier>().NotifyAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Job import failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
