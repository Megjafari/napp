using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace Napp.Api;

public class AiClient(HttpClient http, IOptions<AiOptions> options)
{
    public bool IsConfigured => options.Value is { BaseUrl.Length: > 0, Model.Length: > 0 };

    public async Task<T> AskAsync<T>(string instructions, string question, JsonNode schema, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"{options.Value.BaseUrl.TrimEnd('/')}/v1/chat/completions", new
        {
            model = options.Value.Model,
            temperature = 0,
            max_tokens = 2000,
            reasoning_effort = "none",
            response_format = new { type = "json_schema", json_schema = new { name = "answer", strict = true, schema } },
            messages = new[]
            {
                new { role = "system", content = instructions },
                new { role = "user", content = question }
            }
        }, ct);
        response.EnsureSuccessStatusCode();

        var completion = await response.Content.ReadFromJsonAsync<Completion>(ct);
        var content = completion?.Choices?.FirstOrDefault()?.Message?.Content ?? throw new JsonException("The AI gave no answer");
        return JsonSerializer.Deserialize<T>(content, JsonSerializerOptions.Web) ?? throw new JsonException("The AI gave an empty answer");
    }

    private record Completion(List<Choice>? Choices);
    private record Choice(Message? Message);
    private record Message(string? Content);
}
