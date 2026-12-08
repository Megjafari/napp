using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class LetterWriterTests : DatabaseTest
{
    private readonly FakeTelegram telegram = new();
    private readonly FakeAi ai = new();

    [Fact]
    public async Task Writes_requested_letters_once()
    {
        await SaveJob("1", requested: true);
        await SaveJob("2", requested: false);

        await Write();
        await Write();

        var letters = await Db.Jobs.OrderBy(job => job.ExternalId).Select(job => job.Letter).ToListAsync();
        Assert.Equal(["Hej!", null], letters);
        Assert.Contains("Brev att granska", Assert.Single(telegram.Calls).Body.GetProperty("text").GetString());
    }

    [Fact]
    public async Task Keeps_the_request_when_the_ai_is_down()
    {
        await SaveJob("1", requested: true);
        ai.Status = HttpStatusCode.ServiceUnavailable;
        await Assert.ThrowsAsync<HttpRequestException>(Write);

        ai.Status = HttpStatusCode.OK;
        await Write();

        Assert.Equal("Hej!", (await Db.Jobs.SingleAsync()).Letter);
    }

    [Fact]
    public async Task Gives_up_on_an_unfinished_letter()
    {
        await SaveJob("1", requested: true);
        ai.FinishReason = "length";

        await Write();

        var job = await Db.Jobs.SingleAsync();
        Assert.Null(job.Letter);
        Assert.Null(job.LetterRequestedAt);
        Assert.Contains("gick inte", telegram.Calls.Single().Body.GetProperty("text").GetString());
    }

    private AiClient Client => new(new HttpClient(ai), Options.Create(new AiOptions { BaseUrl = "http://ai", Model = "test" }));

    private Task Write() => new LetterWriter(
        Db,
        Client,
        new CvTailor(Client),
        telegram.CreateClient(),
        NullLogger<LetterWriter>.Instance).WriteAsync(CancellationToken.None);

    private async Task SaveJob(string id, bool requested)
    {
        var job = CreateJob(id);
        job.LetterRequestedAt = requested ? DateTimeOffset.UtcNow : null;
        Db.Jobs.Add(job);
        await Db.SaveChangesAsync();
    }

    private class FakeAi : HttpMessageHandler
    {
        public string FinishReason { get; set; } = "stop";
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content = " Hej!\n" }, finish_reason = FinishReason } } })
            });
    }
}
