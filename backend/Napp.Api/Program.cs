using Microsoft.EntityFrameworkCore;
using Napp.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.Configure<JobTechOptions>(builder.Configuration.GetSection("JobTech"));
builder.Services.AddHttpClient<JobTechClient>(http => http.BaseAddress = new Uri("https://jobsearch.api.jobtechdev.se/"));
builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection("Telegram"));
builder.Services.AddHttpClient<TelegramNotifier>(http => http.BaseAddress = new Uri("https://api.telegram.org"))
    .RemoveAllLoggers();
builder.Services.AddScoped<JobImporter>();
builder.Services.AddHostedService<JobImportService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapHealthChecks("/api/health");

app.MapGet("/api/jobs", (AppDbContext db) => db.Jobs
    .OrderByDescending(job => job.PublishedAt)
    .Select(job => new { job.Id, job.Title, job.Employer, job.City, job.PublishedAt })
    .ToListAsync());

app.MapGet("/api/jobs/{id:int}", async (int id, AppDbContext db) =>
    await db.Jobs.FindAsync(id) is { } job ? Results.Ok(job) : Results.NotFound());

app.MapGet("/api/profile", (AppDbContext db) => db.Profiles.SingleAsync());

app.MapPut("/api/profile", async (Profile profile, AppDbContext db) =>
{
    profile.Id = 1;
    db.Profiles.Update(profile);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
