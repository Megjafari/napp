using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class JobImporterTests : DatabaseTest
{
    [Fact]
    public async Task Imports_every_page_and_saves_each_relevant_job_once()
    {
        var http = new HttpClient(new FakeJobTech(125)) { BaseAddress = new Uri("https://example.com/") };
        var importer = new JobImporter(Db, new JobTechClient(http, Options.Create(new JobTechOptions())));

        Assert.Equal(120, await importer.ImportAsync(CancellationToken.None));
        Assert.Equal(0, await importer.ImportAsync(CancellationToken.None));

        var job = await Db.Jobs.SingleAsync(job => job.ExternalId == "0");
        Assert.Equal("https://example.com/apply", job.ApplyUrl);
        Assert.Equal("job@example.com", job.ApplyEmail);
        Assert.Null((await Db.Jobs.SingleAsync(other => other.ExternalId == "1")).ApplyUrl);
        Assert.Equal("Göteborg", job.City);
        Assert.Equal(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero), job.PublishedAt);
    }

    [Fact]
    public async Task Hides_jobs_outside_the_filter_until_they_are_found_again()
    {
        Db.Jobs.Add(CreateJob("0"));
        Db.Jobs.Add(CreateJob("outside"));
        await Db.SaveChangesAsync();
        var fake = new FakeJobTech(0);
        var http = new HttpClient(fake) { BaseAddress = new Uri("https://example.com/") };
        var importer = new JobImporter(Db, new JobTechClient(http, Options.Create(new JobTechOptions())));

        await importer.ImportAsync(CancellationToken.None);
        Assert.Equal(0, await Db.Jobs.CountAsync(job => job.IsActive));

        fake.Total = 1;
        await importer.ImportAsync(CancellationToken.None);
        Assert.Equal(["0"], await Db.Jobs.Where(job => job.IsActive).Select(job => job.ExternalId).ToListAsync());
    }

    [Fact]
    public async Task Keeps_old_jobs_when_the_search_is_cut_off()
    {
        Db.Jobs.Add(CreateJob("old"));
        await Db.SaveChangesAsync();
        var http = new HttpClient(new FakeJobTech(2200)) { BaseAddress = new Uri("https://example.com/") };

        await new JobImporter(Db, new JobTechClient(http, Options.Create(new JobTechOptions()))).ImportAsync(CancellationToken.None);

        Assert.True((await Db.Jobs.SingleAsync(job => job.ExternalId == "old")).IsActive);
    }

    [Theory]
    [InlineData("a,b", true, "a,b|remote")]
    [InlineData("a,b", false, "a,b")]
    [InlineData("", true, "")]
    public async Task Searches_with_the_saved_filter(string regions, bool includeRemote, string expected)
    {
        var filter = await Db.SearchFilters.SingleAsync();
        filter.Regions = regions.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        filter.IncludeRemote = includeRemote;
        await Db.SaveChangesAsync();
        var fake = new FakeJobTech(1);
        var http = new HttpClient(fake) { BaseAddress = new Uri("https://example.com/") };

        await new JobImporter(Db, new JobTechClient(http, Options.Create(new JobTechOptions()))).ImportAsync(CancellationToken.None);

        Assert.Equal(expected, string.Join('|', fake.Searches));
        Assert.Equal(1, await Db.Jobs.CountAsync());
    }

    private class FakeJobTech(int total) : HttpMessageHandler
    {
        public int Total { get; set; } = total;
        public List<string> Searches { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
            Searches.Add(query["remote"] == "true" ? "remote" : query["region"] ?? "");
            var hits = Enumerable.Range(0, Total)
                .Skip(int.Parse(query["offset"]!))
                .Take(int.Parse(query["limit"]!))
                .Select(id => new
                {
                    id = id.ToString(),
                    headline = id < 120 ? "Junior .NET Developer" : "Senior Architect",
                    webpage_url = $"https://example.com/{id}",
                    publication_date = "2026-12-08T11:00:00",
                    employer = new { name = "Example" },
                    workplace_address = new { municipality = "Göteborg" },
                    description = new { text = "C#" },
                    application_details = new { url = id == 0 ? "https://example.com/apply" : "javascript:alert(1)", email = "job@example.com" }
                });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { hits }) });
        }
    }
}
