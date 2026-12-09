using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class JobMatcherTests : DatabaseTest
{
    private const string GoodAnswer = """
        {
          "requirements": [
            { "name": "C#", "quote": "c# and  ASP.NET", "required": true, "profileLine": 2 },
            { "name": "ASP.NET Core", "quote": "ASP.NET Core", "required": true, "profileLine": 1 },
            { "name": ".NET", "quote": ".NET Developer", "required": true, "profileLine": 99 },
            { "name": "Rust", "quote": "Rust", "required": true, "profileLine": 2 }
          ],
          "seniorQuote": "5 years"
        }
        """;

    private readonly FakeAi ai = new();
    private readonly SearchSchedule schedule = new();

    [Fact]
    public async Task Keeps_only_what_the_ad_and_profile_say()
    {
        await Save("# Kan bra\n- C#");

        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);

        var job = await Db.Jobs.AsNoTracking().SingleAsync();
        Assert.Equal(["C#", "ASP.NET Core", ".NET"], job.Requirements.Select(requirement => requirement.Name));
        Assert.Equal(["C#", null, null], job.Requirements.Select(requirement => requirement.ProfileLine));
        Assert.Null(job.SeniorQuote);
        Assert.Equal(33, job.MatchScore);
    }

    [Theory]
    [InlineData("minst 3 eller fler års erfarenhet", true)]
    [InlineData("flera års erfarenhet", true)]
    [InlineData("a senior engineer", true)]
    [InlineData("minst ett års erfarenhet", false)]
    [InlineData("2+ years of experience", false)]
    public async Task Only_real_senior_demands_count(string quote, bool isSenior)
    {
        var job = CreateJob();
        job.Description = quote;
        Db.Jobs.Add(job);
        await Save("- C#", addJob: false);
        ai.Answer = $$"""{ "requirements": [], "seniorQuote": "{{quote}}" }""";

        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);

        Assert.Equal(isSenior, job.SeniorQuote != null);
    }

    [Fact]
    public async Task Matches_again_only_when_the_profile_changes()
    {
        await Save("- C#");
        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);
        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);
        Assert.Equal(1, ai.Requests);

        await Save("- Java", addJob: false);
        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);
        Assert.Equal(2, ai.Requests);
    }

    [Fact]
    public async Task A_broken_answer_does_not_stop_other_jobs()
    {
        await Save("- C#");
        Db.Jobs.Add(CreateJob("456"));
        await Db.SaveChangesAsync();
        ai.Answer = "{ broken";

        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);

        Assert.Equal(2, ai.Requests);
        Assert.Equal((2, 2), (schedule.Matched, schedule.Total));
        Assert.All(await Db.Jobs.ToListAsync(), job => Assert.Null(job.MatchScore));
    }

    [Fact]
    public async Task Retries_when_the_ai_is_down()
    {
        await Save("- C#");
        ai.Status = HttpStatusCode.ServiceUnavailable;
        await Assert.ThrowsAsync<HttpRequestException>(() => CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None));

        ai.Status = HttpStatusCode.OK;
        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);

        Assert.NotNull((await Db.Jobs.SingleAsync()).MatchScore);
    }

    [Fact]
    public async Task Knows_when_jobs_are_left_to_match()
    {
        await Save("- C#");
        Assert.True(await CreateMatcher().HasPendingAsync(CancellationToken.None));
        Assert.False(await CreateMatcher("").HasPendingAsync(CancellationToken.None));

        await CreateMatcher().MatchAsync(TimeSpan.Zero, CancellationToken.None);

        Assert.False(await CreateMatcher().HasPendingAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData("", "http://ai")]
    [InlineData("- C#", "")]
    public async Task Does_nothing_without_a_profile_or_ai(string profile, string baseUrl)
    {
        await Save(profile);

        await CreateMatcher(baseUrl).MatchAsync(TimeSpan.Zero, CancellationToken.None);

        Assert.Equal(0, ai.Requests);
    }

    private JobMatcher CreateMatcher(string baseUrl = "http://ai") => new(
        Db,
        new AiClient(new HttpClient(ai), Options.Create(new AiOptions { BaseUrl = baseUrl, Model = "test" })),
        schedule,
        NullLogger<JobMatcher>.Instance);

    private async Task Save(string content, bool addJob = true)
    {
        var profile = await Db.Profiles.SingleAsync();
        profile.Content = content;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        if (addJob)
            Db.Jobs.Add(CreateJob());
        await Db.SaveChangesAsync();
    }

    private class FakeAi : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public string Answer { get; set; } = GoodAnswer;
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/v1/chat/completions", request.RequestUri!.AbsolutePath);
            Requests++;
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content = Answer } } } })
            });
        }
    }
}
