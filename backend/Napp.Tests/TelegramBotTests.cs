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
    public async Task Goes_through_jobs_in_one_message()
    {
        await SaveJobs(90, 80, 69);

        await Press("select:1");
        Assert.Equal("editMessageText", telegram.Calls[0].Method);
        Assert.Contains("80 % match", Text(0));

        await Press("skip:2");
        Assert.Contains("Du har valt", Text(2));
        Assert.Equal([1], await Db.Jobs.Where(job => job.IsSelected).Select(job => job.Id).ToListAsync());

        await Press("back");
        Assert.Contains("80 % match", Text(4));
    }

    [Fact]
    public async Task Prepares_selected_jobs()
    {
        await SaveJobs(90);

        await Press("prepare");
        Assert.Contains("Inget nytt", Text(1));

        await Press("select:1");
        await Press("prepare");
        Assert.Contains("Förbereder 1 jobb", Text(5));
        Assert.NotNull(await Db.Jobs.Select(job => job.LetterRequestedAt).SingleAsync());
    }

    [Fact]
    public async Task Pressing_twice_changes_nothing()
    {
        await SaveJobs(90, 80);
        await Press("select:1");

        telegram.FailingMethod = "editMessageText";
        await Press("select:1");

        Assert.Equal("answerCallbackQuery", telegram.Calls[^1].Method);
        Assert.Equal(1, await Db.Jobs.CountAsync(job => job.IsSelected));
    }

    [Fact]
    public async Task Shows_jobs_on_command()
    {
        await SaveJobs(90);

        await Handle(new { update_id = 1, message = new { message_id = 1, chat = new { id = 1 }, text = "/jobb" } });

        Assert.Equal("sendMessage", telegram.Calls.Single().Method);
        Assert.Contains("90 % match", Text(0));
    }

    [Fact]
    public async Task Ignores_other_chats()
    {
        await SaveJobs(90);

        await Press("select:1", chat: 2);

        Assert.False(await Db.Jobs.AnyAsync(job => job.IsSelected));
        Assert.Empty(telegram.Calls);
    }

    private string Text(int call) => telegram.Calls[call].Body.GetProperty("text").GetString()!;

    private async Task SaveJobs(params int[] scores)
    {
        for (var i = 0; i < scores.Length; i++)
        {
            var job = CreateJob(i.ToString());
            job.Id = i + 1;
            job.MatchScore = scores[i];
            Db.Jobs.Add(job);
        }
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private Task Press(string data, long chat = 1) => Handle(new
    {
        update_id = 1,
        callback_query = new { id = "1", data, message = new { message_id = 1, chat = new { id = chat } } }
    });

    private Task Handle(object update)
    {
        var ai = new AiClient(new HttpClient(), Options.Create(new AiOptions { BaseUrl = "http://ai", Model = "test" }));
        return new TelegramBot(telegram.CreateClient(), new JobCards(Db, ai), ai).HandleAsync(JsonSerializer.SerializeToElement(update), CancellationToken.None);
    }
}
