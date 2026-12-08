using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class TelegramNotifierTests : DatabaseTest
{
    private readonly FakeTelegram telegram = new();

    [Fact]
    public async Task Sends_each_good_match_once()
    {
        await SaveJobs(100, 70, 69, null);

        await Notify();
        await Notify();

        Assert.Equal(2, telegram.Messages.Count);
        Assert.Contains("100 %", telegram.Messages[0]);
        Assert.Contains("70 %", telegram.Messages[1]);
    }

    [Fact]
    public async Task Shows_requirements_and_escapes_the_ad()
    {
        var job = CreateJob();
        job.Title = "C# <Developer>";
        job.MatchScore = 80;
        job.Requirements =
        [
            new() { Name = "C#", Quote = "C#", ProfileLine = "C#" },
            new() { Name = "Go & Rust", Quote = "Go" }
        ];
        Db.Jobs.Add(job);
        await Db.SaveChangesAsync();

        await Notify();

        var message = Assert.Single(telegram.Messages);
        Assert.Contains("<b>C# &lt;Developer&gt;</b>", message);
        Assert.Contains("Uppfyller: C#\nSaknar: Go &amp; Rust", message);
    }

    [Fact]
    public async Task Sends_one_list_for_many_jobs()
    {
        await SaveJobs(Enumerable.Repeat<int?>(90, 16).ToArray());

        await Notify();
        await Notify();

        Assert.Contains("och 1 till", Assert.Single(telegram.Messages));
    }

    [Fact]
    public async Task Answers_when_a_requested_search_finds_nothing()
    {
        await SaveJobs(50);

        await Notify(requested: true);

        Assert.Contains("Inga nya jobb", Assert.Single(telegram.Messages));
    }

    [Fact]
    public async Task Says_when_a_search_failed()
    {
        await Notify(requested: true, failed: true);

        Assert.Contains("inte helt klar", Assert.Single(telegram.Messages));
    }

    [Fact]
    public async Task Sends_all_jobs_when_matching_is_off()
    {
        await SaveJobs(null, null);

        await Notify(aiUrl: "");

        Assert.Equal(2, telegram.Messages.Count);
    }

    [Fact]
    public async Task Retries_after_a_failure()
    {
        await SaveJobs(90);
        telegram.Status = HttpStatusCode.InternalServerError;
        await Assert.ThrowsAsync<HttpRequestException>(() => Notify());

        telegram.Status = HttpStatusCode.OK;
        await Notify();

        Assert.Equal(2, telegram.Messages.Count);
    }

    [Fact]
    public async Task Sends_nothing_without_a_token()
    {
        await SaveJobs(90);

        await Notify(requested: true, token: "");

        Assert.Empty(telegram.Messages);
    }

    private Task Notify(bool requested = false, bool failed = false, string token = "1:token", string aiUrl = "http://ai") =>
        new TelegramNotifier(
            new HttpClient(telegram) { BaseAddress = new Uri("https://example.com") },
            Options.Create(new TelegramOptions { BotToken = token, ChatId = "1" }),
            Db,
            new AiClient(new HttpClient(), Options.Create(new AiOptions { BaseUrl = aiUrl, Model = "test" })))
        .NotifyAsync(requested, failed, CancellationToken.None);

    private async Task SaveJobs(params int?[] scores)
    {
        for (var i = 0; i < scores.Length; i++)
        {
            var job = CreateJob(i.ToString());
            job.MatchScore = scores[i];
            Db.Jobs.Add(job);
        }
        await Db.SaveChangesAsync();
    }

    private class FakeTelegram : HttpMessageHandler
    {
        public List<string> Messages { get; } = [];
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/bot1:token/sendMessage", request.RequestUri!.AbsolutePath);
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            Messages.Add(body.RootElement.GetProperty("text").GetString()!);
            return new HttpResponseMessage(Status);
        }
    }
}
