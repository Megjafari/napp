using Microsoft.EntityFrameworkCore;
using Napp.Api;
using Testcontainers.PostgreSql;

namespace Napp.Tests;

public abstract class DatabaseTest : IAsyncLifetime
{
    private readonly PostgreSqlContainer postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    protected AppDbContext Db { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await postgres.StartAsync();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(postgres.GetConnectionString()).Options);
        await Db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await Db.DisposeAsync();
        await postgres.DisposeAsync();
    }

    protected static Job CreateJob(string id = "123") => new()
    {
        ExternalId = id,
        Title = "Junior .NET Developer",
        Employer = "Example",
        City = "Göteborg",
        Description = "C# and ASP.NET Core",
        Url = $"https://example.com/jobs/{id}",
        PublishedAt = DateTimeOffset.UtcNow,
        FirstSeenAt = DateTimeOffset.UtcNow
    };
}
