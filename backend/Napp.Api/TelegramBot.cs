using System.Net;
using System.Text.Json;

namespace Napp.Api;

public class TelegramBot(TelegramClient telegram, JobCards cards, AiClient ai)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public async Task HandleAsync(JsonElement json, CancellationToken ct)
    {
        var update = json.Deserialize<Update>(JsonOptions);
        var message = update?.Message ?? update?.CallbackQuery?.Message;
        if (message is null || message.Chat.Id.ToString() != telegram.ChatId)
            return;

        if (update!.CallbackQuery is { } query)
            await HandleButtonAsync(query, message, ct);
        else if (message.Text?.Trim() is "/jobb" or "/start")
            await SendCardAsync(ct);
    }

    private async Task HandleButtonAsync(CallbackQuery query, Message message, CancellationToken ct)
    {
        string? answer = null;

        switch (query.Data?.Split(':'))
        {
            case ["select" or "skip", var value] when int.TryParse(value, out var id):
                await cards.SelectAsync(id, query.Data.StartsWith("select"), ct);
                break;
            case ["back"]:
                await cards.UndoAsync(ct);
                break;
            case ["prepare"] when !ai.IsConfigured:
                answer = "AI:n är avstängd.";
                break;
            case ["prepare"]:
                var count = await cards.PrepareAsync(ct);
                answer = count > 0 ? $"Förbereder {count} jobb. Du får ett meddelande när de är klara." : "Inget nytt att förbereda.";
                break;
        }

        await ShowCardAsync(message, ct);
        await telegram.CallAsync("answerCallbackQuery", new { callback_query_id = query.Id, text = answer, show_alert = answer != null }, ct);
    }

    private async Task SendCardAsync(CancellationToken ct)
    {
        var card = await cards.CreateAsync(ct);
        await telegram.SendAsync(card.Text, silent: false, ct, card.Keyboard);
    }

    private async Task ShowCardAsync(Message message, CancellationToken ct)
    {
        var card = await cards.CreateAsync(ct);

        try
        {
            await telegram.CallAsync("editMessageText", new
            {
                chat_id = telegram.ChatId,
                message_id = message.MessageId,
                text = card.Text,
                parse_mode = "HTML",
                link_preview_options = new { is_disabled = true },
                reply_markup = card.Keyboard
            }, ct);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
        }
    }

    private record Update(CallbackQuery? CallbackQuery, Message? Message);
    private record CallbackQuery(string Id, string? Data, Message? Message);
    private record Message(int MessageId, Chat Chat, string? Text);
    private record Chat(long Id);
}
