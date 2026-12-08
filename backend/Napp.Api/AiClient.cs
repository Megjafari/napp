using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Napp.Api;

public class AiClient(HttpClient http, IOptions<AiOptions> options)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public bool IsConfigured => options.Value is { BaseUrl.Length: > 0, Model.Length: > 0 };

    public async Task<T> AskAsync<T>(string instructions, string question, JsonNode schema, CancellationToken ct)
    {
        var format = new { type = "json_schema", json_schema = new { name = "answer", strict = true, schema } };
        var answer = await CompleteAsync(instructions, question, temperature: 0, format, ct);
        return JsonSerializer.Deserialize<T>(answer, JsonSerializerOptions.Web) ?? throw new JsonException("The AI gave an empty answer");
    }

    public async Task<string> WriteAsync(string instructions, string question, CancellationToken ct) =>
        (await CompleteAsync(instructions, question, temperature: 0.3, format: null, ct)).Trim();

    private async Task<string> CompleteAsync(string instructions, string question, double temperature, object? format, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync($"{options.Value.BaseUrl.TrimEnd('/')}/v1/chat/completions", new
        {
            model = options.Value.Model,
            temperature,
            max_tokens = 2000,
            reasoning_effort = "none",
            response_format = format,
            messages = new[]
            {
                new { role = "system", content = instructions },
                new { role = "user", content = question }
            }
        }, JsonOptions, ct);
        response.EnsureSuccessStatusCode();

        var completion = await response.Content.ReadFromJsonAsync<Completion>(JsonOptions, ct);
        if (completion?.Choices?.FirstOrDefault() is not { FinishReason: not "length", Message.Content: { } content } || string.IsNullOrWhiteSpace(content))
            throw new JsonException("The AI gave no complete answer");
        return content;
    }

    private record Completion(List<Choice>? Choices);
    private record Choice(Message? Message, string? FinishReason);
    private record Message(string? Content);
}
