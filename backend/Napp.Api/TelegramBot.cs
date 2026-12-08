using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class TelegramBot(TelegramClient telegram, AppDbContext db, AiClient ai)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public async Task HandleAsync(JsonElement json, CancellationToken ct)
    {
        var query = json.Deserialize<Update>(JsonOptions)?.CallbackQuery;
        if (query?.Message is not { } message || message.Chat.Id.ToString() != telegram.ChatId)
            return;

        string? answer = null;

        if (query.Data == "prepare")
        {
            answer = await PrepareAsync(ct);
        }
        else if (ParseJobId(query.Data) is { } id)
        {
            var isSelected = query.Data!.StartsWith("select:");
            await db.Jobs
                .Where(job => job.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(job => job.IsSelected, isSelected), ct);
            await UpdateKeyboardAsync(message, ct);
        }

        await telegram.CallAsync("answerCallbackQuery", new { callback_query_id = query.Id, text = answer }, ct);
    }

    private async Task<string> PrepareAsync(CancellationToken ct)
    {
        if (!ai.IsConfigured)
            return "AI:n är avstängd.";

        var count = await db.Jobs
            .Where(job => job.IsSelected && job.Letter == null && job.LetterRequestedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(job => job.LetterRequestedAt, DateTimeOffset.UtcNow), ct);
        return count > 0 ? $"Skriver brev för {count} jobb." : "Inget nytt att förbereda. Bocka i ett jobb först.";
    }

    private async Task UpdateKeyboardAsync(Message message, CancellationToken ct)
    {
        var ids = (message.ReplyMarkup?.InlineKeyboard ?? [])
            .SelectMany(row => row)
            .Select(button => ParseJobId(button.CallbackData))
            .OfType<int>()
            .ToList();
        var jobs = await db.Jobs.AsNoTracking().Where(job => ids.Contains(job.Id)).ToListAsync(ct);

        try
        {
            await telegram.CallAsync("editMessageReplyMarkup", new
            {
                chat_id = telegram.ChatId,
                message_id = message.MessageId,
                reply_markup = JobChecklist.CreateKeyboard(jobs.OrderBy(job => ids.IndexOf(job.Id)))
            }, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
        }
    }

    private static int? ParseJobId(string? data) =>
        data?.Split(':') is ["select" or "deselect", var value] && int.TryParse(value, out var id) ? id : null;

    private record Update(CallbackQuery? CallbackQuery);
    private record CallbackQuery(string Id, string? Data, Message? Message);
    private record Message(int MessageId, Chat Chat, Keyboard? ReplyMarkup);
    private record Chat(long Id);
    private record Keyboard(List<List<Button>> InlineKeyboard);
    private record Button(string? CallbackData);
}
