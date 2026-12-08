using Microsoft.EntityFrameworkCore;
using Napp.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.Configure<JobTechOptions>(builder.Configuration.GetSection("JobTech"));
builder.Services.AddHttpClient<JobTechClient>(http => http.BaseAddress = new Uri("https://jobsearch.api.jobtechdev.se/"));
builder.Services.AddScoped<JobImporter>();
builder.Services.AddHostedService<JobImportService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapHealthChecks("/api/health");

app.Run();
