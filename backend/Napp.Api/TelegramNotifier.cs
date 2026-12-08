using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Napp.Api;

public class TelegramNotifier(HttpClient http, IOptions<TelegramOptions> options, AppDbContext db, AiClient ai)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    private const int MinScore = 70;
    private const int MaxMessages = 10;
    private const int MaxListed = 15;

    public async Task NotifyAsync(bool requested, bool failed, CancellationToken ct)
    {
        if (options.Value is not { BotToken.Length: > 0, ChatId.Length: > 0 })
            return;

        var silent = !requested;
        var matching = ai.IsConfigured;
        var jobs = await db.Jobs
            .Where(job => job.IsActive && job.NotifiedAt == null && (!matching || job.MatchScore >= MinScore))
            .OrderByDescending(job => job.MatchScore)
            .ThenByDescending(job => job.PublishedAt)
            .ToListAsync(ct);

        if (jobs.Count > MaxMessages)
        {
            await SendAsync(CreateList(jobs), silent, ct);
            jobs.ForEach(job => job.NotifiedAt = DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            foreach (var job in jobs)
            {
                await SendAsync(CreateMessage(job), silent, ct, new { text = "Öppna annonsen", url = job.Url });
                job.NotifiedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
            }
        }

        if (failed)
            await SendAsync("Sökningen blev inte helt klar. Försök igen med Sök och matcha.", silent, ct);
        else if (requested && jobs.Count == 0)
            await SendAsync("Klart! Inga nya jobb som passar.", silent, ct);
    }

    private static string CreateList(List<Job> jobs)
    {
        var lines = jobs.Take(MaxListed).Select(job =>
            $"{(job.MatchScore is { } score ? $"{score} % · " : "")}<a href=\"{Encode(job.Url)}\">{Encode(job.Title)}</a>, {Encode(job.Employer)}");
        var rest = jobs.Count > MaxListed ? $"\n\n… och {jobs.Count - MaxListed} till i Napp" : "";
        return $"{jobs.Count} nya napp!\n\n{string.Join('\n', lines)}{rest}";
    }

    private static string CreateMessage(Job job)
    {
        var met = job.Requirements.Where(requirement => requirement.ProfileLine != null).Select(requirement => requirement.Name).ToList();
        var missing = job.Requirements.Where(requirement => requirement.ProfileLine == null).Select(requirement => requirement.Name).ToList();

        var lines = new List<string?>
        {
            job.MatchScore is { } score ? $"Napp! {score} % match" : "Du har fått napp!",
            "",
            $"<b>{Encode(job.Title)}</b>",
            Encode(job.Employer),
            job.City is null ? null : Encode(job.City)
        };
        if (job.Requirements.Count > 0)
            lines.Add("");
        if (met.Count > 0)
            lines.Add($"Uppfyller: {Encode(string.Join(", ", met))}");
        if (missing.Count > 0)
            lines.Add($"Saknar: {Encode(string.Join(", ", missing))}");
        return string.Join('\n', lines.Where(line => line != null));
    }

    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    private async Task SendAsync(string text, bool silent, CancellationToken ct, object? button = null)
    {
        using var response = await http.PostAsJsonAsync($"/bot{options.Value.BotToken}/sendMessage", new
        {
            chat_id = options.Value.ChatId,
            text,
            parse_mode = "HTML",
            disable_notification = silent,
            link_preview_options = new { is_disabled = true },
            reply_markup = button is null ? null : new { inline_keyboard = new[] { new[] { button } } }
        }, JsonOptions, ct);
        response.EnsureSuccessStatusCode();
    }
}
