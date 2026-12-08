namespace Napp.Api;

public class JobMatchService(IServiceScopeFactory scopes, ILogger<JobMatchService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<JobMatcher>().MatchAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Job matching failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
