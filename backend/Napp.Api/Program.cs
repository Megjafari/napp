using Microsoft.EntityFrameworkCore;
using Napp.Api;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Exceptions;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.Configure<JobTechOptions>(builder.Configuration.GetSection("JobTech"));
builder.Services.AddHttpClient<JobTechClient>(http => http.BaseAddress = new Uri("https://jobsearch.api.jobtechdev.se/"));
builder.Services.Configure<TelegramOptions>(builder.Configuration.GetSection("Telegram"));
builder.Services.AddHttpClient<TelegramClient>(http => http.BaseAddress = new Uri("https://api.telegram.org"))
    .RemoveAllLoggers();
builder.Services.Configure<AiOptions>(builder.Configuration.GetSection("Ai"));
builder.Services.AddHttpClient<AiClient>(http => http.Timeout = TimeSpan.FromMinutes(5));
builder.Services.AddScoped<JobImporter>();
builder.Services.AddScoped<JobMatcher>();
builder.Services.AddScoped<TelegramNotifier>();
builder.Services.AddScoped<TelegramBot>();
builder.Services.AddScoped<JobCards>();
builder.Services.AddScoped<LetterWriter>();
builder.Services.AddScoped<CvTailor>();
builder.Services.AddScoped<CvReader>();
builder.Services.AddSingleton<SearchSchedule>();
builder.Services.AddHostedService<JobSearchService>();
builder.Services.AddHostedService<TelegramBotService>();
builder.Services.AddHostedService<LetterService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapHealthChecks("/api/health");

app.MapGet("/api/jobs", (AppDbContext db) => db.Jobs
    .Where(job => job.IsActive || job.AppliedAt != null)
    .OrderByDescending(job => job.MatchScore ?? -1)
    .ThenByDescending(job => job.PublishedAt)
    .Select(job => new { job.Id, job.Title, job.Employer, job.City, job.PublishedAt, job.MatchScore, job.IsSelected, HasLetter = job.Letter != null, job.AppliedAt })
    .ToListAsync());

app.MapGet("/api/jobs/{id:int}", async (int id, AppDbContext db) =>
    await db.Jobs.FindAsync(id) is { } job ? Results.Ok(job) : Results.NotFound());

app.MapPost("/api/jobs/{id:int}/letter", async (int id, AppDbContext db) =>
    await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
        .SetProperty(job => job.IsSelected, true)
        .SetProperty(job => job.Letter, (string?)null)
        .SetProperty(job => job.Cv, (string?)null)
        .SetProperty(job => job.LetterRequestedAt, DateTimeOffset.UtcNow)) > 0 ? Results.Accepted() : Results.NotFound());

app.MapPut("/api/jobs/{id:int}/letter", async (int id, TextRequest request, AppDbContext db) =>
    await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
        .SetProperty(job => job.Letter, request.Text)) > 0 ? Results.NoContent() : Results.NotFound());

app.MapPut("/api/jobs/{id:int}/cv", async (int id, TextRequest request, AppDbContext db) =>
    await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
        .SetProperty(job => job.Cv, request.Text)) > 0 ? Results.NoContent() : Results.NotFound());

app.MapPut("/api/jobs/{id:int}/applied", (int id, AppDbContext db) => SetAppliedAsync(id, DateTimeOffset.UtcNow, db));

app.MapDelete("/api/jobs/{id:int}/applied", (int id, AppDbContext db) => SetAppliedAsync(id, null, db));

app.MapPut("/api/profile/cv", async (TextRequest request, AppDbContext db) =>
{
    await db.Profiles.ExecuteUpdateAsync(update => update.SetProperty(profile => profile.Cv, request.Text));
    return Results.NoContent();
});

app.MapPost("/api/profile/cv/pdf", async (HttpRequest request, CvReader reader, CancellationToken ct) =>
{
    if (request.ContentType != "application/pdf")
        return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

    using var pdf = new MemoryStream();
    await request.Body.CopyToAsync(pdf, ct);

    try
    {
        var text = await reader.ReadAsync(pdf.ToArray(), ct);
        return text.Length > 0 ? Results.Ok(new TextRequest(text)) : Results.UnprocessableEntity();
    }
    catch (Exception ex) when (ex is PdfDocumentFormatException or PdfDocumentEncryptedException)
    {
        return Results.UnprocessableEntity();
    }
});

app.MapGet("/api/profile", (AppDbContext db) => db.Profiles.SingleAsync());

app.MapPut("/api/profile", async (Profile profile, AppDbContext db) =>
{
    var saved = await db.Profiles.SingleAsync();
    if (saved.Content != profile.Content)
    {
        saved.Content = profile.Content;
        saved.UpdatedAt = DateTimeOffset.UtcNow;
    }
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapGet("/api/filter", (AppDbContext db) => db.SearchFilters.SingleAsync());

app.MapPut("/api/filter", async (SearchFilter filter, AppDbContext db) =>
{
    filter.Id = 1;
    db.SearchFilters.Update(filter);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapGet("/api/search", (SearchSchedule schedule) => new { schedule.IsRunning, schedule.Matched, schedule.Total });

app.MapPost("/api/search", (SearchSchedule schedule) =>
{
    schedule.SearchNow();
    return Results.Accepted();
});

app.Run();

static async Task<IResult> SetAppliedAsync(int id, DateTimeOffset? appliedAt, AppDbContext db) =>
    await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
        .SetProperty(job => job.AppliedAt, appliedAt)) > 0 ? Results.NoContent() : Results.NotFound();

public record TextRequest(string Text);
