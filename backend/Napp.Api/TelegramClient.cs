using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Napp.Api;

public class TelegramClient(HttpClient http, IOptions<TelegramOptions> options)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    public string ChatId => options.Value.ChatId;
    public bool IsConfigured => options.Value is { BotToken.Length: > 0, ChatId.Length: > 0 };

    public async Task<JsonElement> CallAsync(string method, object payload, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"/bot{options.Value.BotToken}/{method}", payload, JsonOptions, ct);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        return body.GetProperty("result");
    }
}
