using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class TelegramNotifier(TelegramClient telegram, JobCards cards, AppDbContext db)
{
    public async Task NotifyAsync(bool requested, bool failed, CancellationToken ct)
    {
        if (!telegram.IsConfigured)
            return;

        var silent = !requested;
        var jobs = await cards.New.ToListAsync(ct);

        if (jobs.Count > 0)
        {
            var card = await cards.CreateAsync(ct);
            await telegram.SendAsync(card.Text, silent, ct, card.Keyboard);
            jobs.ForEach(job => job.NotifiedAt = DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
        }

        if (failed)
            await telegram.SendAsync("Sökningen blev inte helt klar. Försök igen med Sök och matcha.", silent, ct);
        else if (requested && jobs.Count == 0)
            await telegram.SendAsync("Klart! Inga nya jobb som passar. Skriv /jobb för att se jobb du inte har gått igenom.", silent, ct);
    }
}
