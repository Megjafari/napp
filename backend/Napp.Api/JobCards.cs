using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public record Card(string Text, object Keyboard);

public class JobCards(AppDbContext db, AiClient ai)
{
    private IQueryable<Job> Good => ai.IsConfigured
        ? db.Jobs.Where(job => job.IsActive && job.MatchScore >= JobScore.GoodMatch)
        : db.Jobs.Where(job => job.IsActive);

    private IQueryable<Job> Unreviewed => Good.Where(job => job.ReviewedAt == null && job.AppliedAt == null && !job.IsSelected);

    private IQueryable<Job> Undoable => db.Jobs.Where(job => job.IsActive && job.ReviewedAt != null && job.LetterRequestedAt == null && job.AppliedAt == null);

    private IQueryable<Job> Selected => db.Jobs.Where(job => job.IsSelected && job.LetterRequestedAt == null && job.Letter == null);

    public IQueryable<Job> New => Unreviewed.Where(job => job.NotifiedAt == null);

    public async Task<Card> CreateAsync(CancellationToken ct)
    {
        var job = await Unreviewed.OrderByDescending(job => job.MatchScore).ThenByDescending(job => job.PublishedAt).FirstOrDefaultAsync(ct);
        var back = await Undoable.AnyAsync(ct) ? new[] { Button("Tillbaka", "back") } : [];
        if (job is null)
            return await CreateSummaryAsync(back, ct);

        var count = await Unreviewed.CountAsync(ct);
        var met = job.Requirements.Where(requirement => requirement.ProfileLine != null).Select(requirement => requirement.Name).ToList();
        var missing = job.Requirements.Where(requirement => requirement.ProfileLine == null).Select(requirement => requirement.Name).ToList();
        var parts = new List<string>
        {
            $"<b>{Encode(job.Title, 150)}</b>\n{Encode(string.Join(" · ", new[] { job.Employer, job.City }.Where(text => !string.IsNullOrEmpty(text))), 150)}"
        };
        if (job.MatchScore is { } score)
            parts.Add($"<b>{score} % match</b>");
        if (met.Count > 0)
            parts.Add($"<b>Du har</b>\n{Encode(string.Join(", ", met), 500)}");
        if (missing.Count > 0)
            parts.Add($"<b>Du saknar</b>\n{Encode(string.Join(", ", missing), 500)}");
        parts.Add($"<i>{count} jobb att gå igenom</i>");

        return new Card(string.Join("\n\n", parts), CreateKeyboard(
            [Button("Hoppa över", $"skip:{job.Id}"), Button("Välj", $"select:{job.Id}")],
            [new { text = "Läs annonsen", url = job.Url }],
            back));
    }

    public async Task SelectAsync(int id, bool isSelected, CancellationToken ct) =>
        await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(job => job.IsSelected, isSelected)
            .SetProperty(job => job.ReviewedAt, DateTimeOffset.UtcNow), ct);

    public async Task UndoAsync(CancellationToken ct)
    {
        var id = await Undoable.OrderByDescending(job => job.ReviewedAt).Select(job => (int?)job.Id).FirstOrDefaultAsync(ct);
        await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
            .SetProperty(job => job.IsSelected, false)
            .SetProperty(job => job.ReviewedAt, (DateTimeOffset?)null), ct);
    }

    public Task<int> PrepareAsync(CancellationToken ct) =>
        Selected.ExecuteUpdateAsync(update => update.SetProperty(job => job.LetterRequestedAt, DateTimeOffset.UtcNow), ct);

    private async Task<Card> CreateSummaryAsync(object[] back, CancellationToken ct)
    {
        var titles = await Selected.OrderByDescending(job => job.MatchScore).Select(job => job.Title).ToListAsync(ct);
        if (titles.Count == 0)
            return new Card("<b>Allt är genomgånget</b>\n\nDu har inga valda jobb som väntar.", CreateKeyboard(back));

        var list = string.Join('\n', titles.Take(20).Select(title => $"- {Encode(title, 100)}"));
        var rest = titles.Count > 20 ? $"\n… och {titles.Count - 20} till" : "";
        return new Card($"<b>Allt är genomgånget</b>\n\nDu har valt:\n{list}{rest}", CreateKeyboard([Button($"Förbered valda ({titles.Count})", "prepare")], back));
    }

    private static object CreateKeyboard(params object[][] rows) => new { inline_keyboard = rows.Where(row => row.Length > 0) };

    private static object Button(string text, string data) => new { text, callback_data = data };

    private static string Encode(string text, int length) => WebUtility.HtmlEncode(text.Length > length ? $"{text[..(length - 1)]}…" : text);
}
