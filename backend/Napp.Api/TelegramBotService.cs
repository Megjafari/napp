namespace Napp.Api;

public class TelegramBotService(IServiceScopeFactory scopes, ILogger<TelegramBotService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        long offset = 0;

        while (true)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var telegram = scope.ServiceProvider.GetRequiredService<TelegramClient>();
                if (!telegram.IsConfigured)
                    return;

                var updates = await telegram.CallAsync("getUpdates", new
                {
                    offset,
                    timeout = 50,
                    allowed_updates = new[] { "callback_query", "message" }
                }, stoppingToken);

                foreach (var update in updates.EnumerateArray())
                {
                    offset = update.GetProperty("update_id").GetInt64() + 1;
                    await scope.ServiceProvider.GetRequiredService<TelegramBot>().HandleAsync(update, stoppingToken);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Telegram bot failed");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
