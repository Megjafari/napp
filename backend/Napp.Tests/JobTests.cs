using Microsoft.EntityFrameworkCore;
using Napp.Api;
using Testcontainers.PostgreSql;

namespace Napp.Tests;

public class JobTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public Task InitializeAsync() => postgres.StartAsync();

    public Task DisposeAsync() => postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Same_job_cannot_be_saved_twice()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(postgres.GetConnectionString()).Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();

        db.Jobs.Add(CreateJob());
        await db.SaveChangesAsync();
        db.Jobs.Add(CreateJob());

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(1, await db.Jobs.CountAsync());
    }

    private static Job CreateJob() => new()
    {
        ExternalId = "123",
        Title = "Junior .NET Developer",
        Employer = "Example",
        City = "Göteborg",
        Description = "C# and ASP.NET Core",
        Url = "https://example.com/jobs/123",
        PublishedAt = DateTimeOffset.UtcNow,
        FirstSeenAt = DateTimeOffset.UtcNow
    };
}
