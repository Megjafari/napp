using System.Net;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class TelegramNotifierTests : DatabaseTest
{
    private readonly FakeTelegram telegram = new();

    private List<string> Messages => telegram.Calls.Select(call => call.Body.GetProperty("text").GetString()!).ToList();

    [Fact]
    public async Task Sends_one_message_for_new_good_matches()
    {
        await SaveJobs(70, 100, 69, null);

        await Notify();
        await Notify();

        var message = Assert.Single(Messages);
        Assert.Contains("100 % match", message);
        Assert.Contains("2 jobb att gå igenom", message);
    }

    [Fact]
    public async Task Creates_a_card_and_escapes_the_ad()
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

        Assert.Contains("<b>C# &lt;Developer&gt;</b>", Messages.Single());
        Assert.Contains("<b>Du har</b>\nC#", Messages.Single());
        Assert.Contains("<b>Du saknar</b>\nGo &amp; Rust", Messages.Single());
        var buttons = telegram.Calls.Single().Body.GetProperty("reply_markup").GetProperty("inline_keyboard")[0];
        Assert.Equal($"skip:{job.Id}", buttons[0].GetProperty("callback_data").GetString());
        Assert.Equal($"select:{job.Id}", buttons[1].GetProperty("callback_data").GetString());
    }

    [Fact]
    public async Task Answers_when_a_requested_search_finds_nothing()
    {
        await SaveJobs(50);

        await Notify(requested: true);

        Assert.Contains("Inga nya jobb", Assert.Single(Messages));
    }

    [Fact]
    public async Task Says_when_a_search_failed()
    {
        await Notify(requested: true, failed: true);

        Assert.Contains("inte helt klar", Assert.Single(Messages));
    }

    [Fact]
    public async Task Sends_all_jobs_when_matching_is_off()
    {
        await SaveJobs(null, null);

        await Notify(aiUrl: "");

        Assert.Contains("2 jobb", Assert.Single(Messages));
    }

    [Fact]
    public async Task Retries_after_a_failure()
    {
        await SaveJobs(90);
        telegram.Status = HttpStatusCode.InternalServerError;
        await Assert.ThrowsAsync<HttpRequestException>(() => Notify());

        telegram.Status = HttpStatusCode.OK;
        await Notify();

        Assert.Equal(2, Messages.Count);
    }

    [Fact]
    public async Task Sends_nothing_without_a_token()
    {
        await SaveJobs(90);

        await Notify(requested: true, token: "");

        Assert.Empty(Messages);
    }

    private Task Notify(bool requested = false, bool failed = false, string token = "1:token", string aiUrl = "http://ai") =>
        new TelegramNotifier(
            telegram.CreateClient(token),
            new JobCards(Db, new AiClient(new HttpClient(), Options.Create(new AiOptions { BaseUrl = aiUrl, Model = "test" }))),
            Db)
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
}
