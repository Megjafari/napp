using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class FakeTelegram : HttpMessageHandler
{
    public List<(string Method, JsonElement Body)> Calls { get; } = [];
    public string? FailingMethod { get; set; }
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    public TelegramClient CreateClient(string token = "1:token") => new(
        new HttpClient(this) { BaseAddress = new Uri("https://example.com") },
        Options.Create(new TelegramOptions { BotToken = token, ChatId = "1" }));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Assert.StartsWith("/bot1:token/", request.RequestUri!.AbsolutePath);
        var body = await request.Content!.ReadFromJsonAsync<JsonElement>(ct);
        Calls.Add((request.RequestUri.Segments[^1], body));
        return new HttpResponseMessage(Calls[^1].Method == FailingMethod ? HttpStatusCode.BadRequest : Status) { Content = JsonContent.Create(new { result = true }) };
    }
}
