using Microsoft.EntityFrameworkCore;
using Napp.Api;
using System.Text;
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

app.MapGet("/api/cvs", (AppDbContext db) => db.Cvs.OrderByDescending(cv => cv.Language).ToListAsync());

app.MapPut("/api/cvs/{language:regex(^(sv|en)$)}", async (string language, TextRequest request, AppDbContext db) =>
{
    var cv = await GetCvAsync(language, db);
    cv.Text = request.Text;
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapPost("/api/cvs/{language:regex(^(sv|en)$)}/file", async (string language, string name, HttpRequest request, CvReader reader, AppDbContext db, CancellationToken ct) =>
{
    if (request.ContentType is not ("application/pdf" or "text/plain"))
        return Results.StatusCode(StatusCodes.Status415UnsupportedMediaType);

    using var file = new MemoryStream();
    await request.Body.CopyToAsync(file, ct);

    string text;
    try
    {
        text = request.ContentType == "text/plain" ? Encoding.UTF8.GetString(file.ToArray()).Trim() : await reader.ReadAsync(file.ToArray(), ct);
    }
    catch (Exception ex) when (ex is PdfDocumentFormatException or PdfDocumentEncryptedException)
    {
        return Results.UnprocessableEntity();
    }
    if (text.Length == 0)
        return Results.UnprocessableEntity();

    var cv = await GetCvAsync(language, db);
    (cv.Text, cv.FileName, cv.File, cv.ContentType) = (text, Path.GetFileName(name), file.ToArray(), request.ContentType);
    await db.SaveChangesAsync(ct);
    return Results.Ok(cv);
});

app.MapGet("/api/cvs/{language}/file", async (string language, HttpResponse response, AppDbContext db) =>
{
    if (await db.Cvs.FindAsync(language) is not { File: { } file, ContentType: { } type })
        return Results.NotFound();

    response.Headers.XContentTypeOptions = "nosniff";
    return Results.File(file, type == "text/plain" ? "text/plain; charset=utf-8" : type);
});

app.MapDelete("/api/cvs/{language}", async (string language, AppDbContext db) =>
    await db.Cvs.Where(cv => cv.Language == language).ExecuteDeleteAsync() > 0 ? Results.NoContent() : Results.NotFound());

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

static async Task<CvDocument> GetCvAsync(string language, AppDbContext db)
{
    if (await db.Cvs.FindAsync(language) is { } cv)
        return cv;

    cv = new CvDocument { Language = language };
    db.Cvs.Add(cv);
    return cv;
}

static async Task<IResult> SetAppliedAsync(int id, DateTimeOffset? appliedAt, AppDbContext db) =>
    await db.Jobs.Where(job => job.Id == id).ExecuteUpdateAsync(update => update
        .SetProperty(job => job.AppliedAt, appliedAt)) > 0 ? Results.NoContent() : Results.NotFound();

public record TextRequest(string Text);
