using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class TelegramBotTests : DatabaseTest
{
    private readonly FakeTelegram telegram = new();

    [Fact]
    public async Task Selects_and_deselects_a_job()
    {
        var job = await SaveJob();

        await Press($"select:{job.Id}", job.Id);
        Assert.True(await IsSelected());
        Assert.Equal(["editMessageReplyMarkup", "answerCallbackQuery"], telegram.Calls.Select(call => call.Method));
        Assert.Contains($"deselect:{job.Id}", telegram.Calls[0].Body.ToString());

        await Press($"deselect:{job.Id}", job.Id);
        Assert.False(await IsSelected());
    }

    [Fact]
    public async Task Pressing_twice_keeps_the_job_selected()
    {
        var job = await SaveJob();
        await Press($"select:{job.Id}", job.Id);

        telegram.Status = HttpStatusCode.BadRequest;
        await Assert.ThrowsAsync<HttpRequestException>(() => Press($"select:{job.Id}", job.Id));

        Assert.True(await IsSelected());
        Assert.Equal("answerCallbackQuery", telegram.Calls[^1].Method);
    }

    [Fact]
    public async Task Prepares_selected_jobs()
    {
        var job = await SaveJob();

        await Press("prepare", job.Id);
        Assert.Contains("Inget nytt", telegram.Calls[^1].Body.GetProperty("text").GetString());

        await Press($"select:{job.Id}", job.Id);
        await Press("prepare", job.Id);
        Assert.Contains("1 jobb", telegram.Calls[^1].Body.GetProperty("text").GetString());
        Assert.NotNull(await Db.Jobs.Select(saved => saved.LetterRequestedAt).SingleAsync());
    }

    [Fact]
    public async Task Ignores_other_chats()
    {
        var job = await SaveJob();

        await Press($"select:{job.Id}", job.Id, chat: 2);

        Assert.False(await IsSelected());
        Assert.Empty(telegram.Calls);
    }

    private async Task<Job> SaveJob()
    {
        var job = CreateJob();
        Db.Jobs.Add(job);
        await Db.SaveChangesAsync();
        return job;
    }

    private Task<bool> IsSelected() => Db.Jobs.Select(job => job.IsSelected).SingleAsync();

    private Task Press(string data, int jobId, long chat = 1) =>
        new TelegramBot(telegram.CreateClient(), Db, new AiClient(new HttpClient(), Options.Create(new AiOptions { BaseUrl = "http://ai", Model = "test" }))).HandleAsync(JsonSerializer.SerializeToElement(new
        {
            update_id = 1,
            callback_query = new
            {
                id = "1",
                data,
                message = new
                {
                    message_id = 1,
                    chat = new { id = chat },
                    reply_markup = new { inline_keyboard = new[] { new[] { new { text = "Job", callback_data = $"select:{jobId}" } } } }
                }
            }
        }), CancellationToken.None);
}
