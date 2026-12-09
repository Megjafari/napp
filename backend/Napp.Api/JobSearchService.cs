using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class JobSearchService(SearchSchedule schedule, IServiceScopeFactory scopes, ILogger<JobSearchService> logger) : BackgroundService
{
    private static readonly TimeSpan NightRest = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (await HasUnfinishedWorkAsync(stoppingToken))
        {
            logger.LogInformation("Continuing an unfinished search");
            schedule.SearchNow();
        }

        while (true)
        {
            var requested = await schedule.WaitAsync(stoppingToken);

            var imported = await RunAsync<JobImporter>(async importer =>
            {
                var count = await importer.ImportAsync(stoppingToken);
                logger.LogInformation("Imported {Count} new jobs", count);
            }, stoppingToken);
            var matched = await RunAsync<JobMatcher>(matcher => matcher.MatchAsync(requested ? TimeSpan.Zero : NightRest, stoppingToken), stoppingToken);
            await RunAsync<TelegramNotifier>(notifier => notifier.NotifyAsync(requested, failed: !imported || !matched, stoppingToken), stoppingToken);

            schedule.Finish();
        }
    }

    private async Task<bool> HasUnfinishedWorkAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        try
        {
            return await scope.ServiceProvider.GetRequiredService<JobMatcher>().HasPendingAsync(ct)
                || await scope.ServiceProvider.GetRequiredService<JobCards>().New.AnyAsync(ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not check for an unfinished search");
            return false;
        }
    }

    private async Task<bool> RunAsync<T>(Func<T, Task> run, CancellationToken ct) where T : notnull
    {
        try
        {
            using var scope = scopes.CreateScope();
            await run(scope.ServiceProvider.GetRequiredService<T>());
            return true;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "{Step} failed", typeof(T).Name);
            return false;
        }
    }
}
