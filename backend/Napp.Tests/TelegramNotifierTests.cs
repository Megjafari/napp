using System.Net;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class TelegramNotifierTests : DatabaseTest
{
    private readonly FakeTelegram telegram = new();

    [Fact]
    public async Task Sends_each_job_once()
    {
        await SaveJobs(2);

        await CreateNotifier().NotifyAsync(silent: false, CancellationToken.None);
        await CreateNotifier().NotifyAsync(silent: false, CancellationToken.None);

        Assert.Equal(2, telegram.Requests);
    }

    [Fact]
    public async Task Sends_one_summary_for_many_jobs()
    {
        await SaveJobs(11);

        await CreateNotifier().NotifyAsync(silent: false, CancellationToken.None);
        await CreateNotifier().NotifyAsync(silent: false, CancellationToken.None);

        Assert.Equal(1, telegram.Requests);
    }

    [Fact]
    public async Task Retries_after_a_failure()
    {
        await SaveJobs(1);
        telegram.Status = HttpStatusCode.InternalServerError;
        await Assert.ThrowsAsync<HttpRequestException>(() => CreateNotifier().NotifyAsync(silent: false, CancellationToken.None));

        telegram.Status = HttpStatusCode.OK;
        await CreateNotifier().NotifyAsync(silent: false, CancellationToken.None);

        Assert.Equal(2, telegram.Requests);
    }

    [Fact]
    public async Task Sends_nothing_without_a_token()
    {
        await SaveJobs(1);

        await CreateNotifier(token: "").NotifyAsync(silent: false, CancellationToken.None);

        Assert.Equal(0, telegram.Requests);
    }

    private TelegramNotifier CreateNotifier(string token = "1:token") => new(
        new HttpClient(telegram) { BaseAddress = new Uri("https://example.com") },
        Options.Create(new TelegramOptions { BotToken = token, ChatId = "1" }),
        Db);

    private async Task SaveJobs(int count)
    {
        Db.Jobs.AddRange(Enumerable.Range(0, count).Select(id => CreateJob(id.ToString())));
        await Db.SaveChangesAsync();
    }

    private class FakeTelegram : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/bot1:token/sendMessage", request.RequestUri!.AbsolutePath);
            Requests++;
            return Task.FromResult(new HttpResponseMessage(Status));
        }
    }
}
