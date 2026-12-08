using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Napp.Api;

public class TelegramNotifier(HttpClient http, IOptions<TelegramOptions> options, AppDbContext db)
{
    private const int MaxMessages = 10;

    public async Task NotifyAsync(bool silent, CancellationToken ct)
    {
        if (options.Value is not { BotToken.Length: > 0, ChatId.Length: > 0 })
            return;

        var jobs = await db.Jobs.Where(job => job.IsActive && job.NotifiedAt == null).OrderBy(job => job.PublishedAt).ToListAsync(ct);

        if (jobs.Count > MaxMessages)
        {
            await SendAsync(new { chat_id = options.Value.ChatId, text = $"🎣 {jobs.Count} nya jobb i Napp!", disable_notification = silent }, ct);
            jobs.ForEach(job => job.NotifiedAt = DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
            return;
        }

        foreach (var job in jobs)
        {
            await SendAsync(CreateMessage(job, silent), ct);
            job.NotifiedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    private object CreateMessage(Job job, bool silent) => new
    {
        chat_id = options.Value.ChatId,
        text = $"🎣 Du har fått napp!\n\n{job.Title}\n{job.Employer}\n{job.City}",
        disable_notification = silent,
        reply_markup = new { inline_keyboard = new[] { new[] { new { text = "Öppna annonsen", url = job.Url } } } }
    };

    private async Task SendAsync(object message, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"/bot{options.Value.BotToken}/sendMessage", message, ct);
        response.EnsureSuccessStatusCode();
    }
}
