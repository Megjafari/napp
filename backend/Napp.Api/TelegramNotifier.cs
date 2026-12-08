using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class TelegramNotifier(TelegramClient telegram, AppDbContext db, AiClient ai)
{
    private const int MinScore = 70;
    private const int JobsPerMessage = 10;

    public async Task NotifyAsync(bool requested, bool failed, CancellationToken ct)
    {
        if (!telegram.IsConfigured)
            return;

        var silent = !requested;
        var matching = ai.IsConfigured;
        var jobs = await db.Jobs
            .Where(job => job.IsActive && job.NotifiedAt == null && (!matching || job.MatchScore >= MinScore))
            .OrderByDescending(job => job.MatchScore)
            .ThenByDescending(job => job.PublishedAt)
            .ToListAsync(ct);

        foreach (var group in jobs.Chunk(JobsPerMessage))
        {
            await telegram.SendAsync(JobChecklist.CreateText(group), silent, ct, JobChecklist.CreateKeyboard(group));
            foreach (var job in group)
                job.NotifiedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
        }

        if (failed)
            await telegram.SendAsync("Sökningen blev inte helt klar. Försök igen med Sök och matcha.", silent, ct);
        else if (requested && jobs.Count == 0)
            await telegram.SendAsync("Klart! Inga nya jobb som passar.", silent, ct);
    }
}
