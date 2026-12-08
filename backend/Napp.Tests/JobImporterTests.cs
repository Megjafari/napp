using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Napp.Api;
using Testcontainers.PostgreSql;

namespace Napp.Tests;

public class JobImporterTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public Task InitializeAsync() => postgres.StartAsync();

    public Task DisposeAsync() => postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Imports_every_page_and_saves_each_relevant_job_once()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        var http = new HttpClient(new FakeJobTech(125)) { BaseAddress = new Uri("https://example.com/") };
        var importer = new JobImporter(db, new JobTechClient(http, Options.Create(new JobTechOptions())));

        Assert.Equal(120, await importer.ImportAsync(CancellationToken.None));
        Assert.Equal(0, await importer.ImportAsync(CancellationToken.None));

        var job = await db.Jobs.SingleAsync(job => job.ExternalId == "0");
        Assert.Equal("Göteborg", job.City);
        Assert.Equal(new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero), job.PublishedAt);
    }

    private class FakeJobTech(int total) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
            var hits = Enumerable.Range(0, total)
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
                    description = new { text = "C#" }
                });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { hits }) });
        }
    }
}
