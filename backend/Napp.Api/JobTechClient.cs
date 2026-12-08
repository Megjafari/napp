using System.Text.Json;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Options;

namespace Napp.Api;

public class JobTechClient(HttpClient http, IOptions<JobTechOptions> options)
{
    private const int PageSize = 100;
    private const int MaxOffset = 2000;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    private static readonly TimeZoneInfo Stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    public async Task<List<Job>> GetJobsAsync(CancellationToken ct)
    {
        var jobs = new List<Job>();

        for (var offset = 0; offset <= MaxOffset; offset += PageSize)
        {
            var response = await http.GetFromJsonAsync<SearchResponse>(BuildUrl(offset), JsonOptions, ct);
            jobs.AddRange(response!.Hits.Select(ToJob));

            if (response.Hits.Count < PageSize)
                break;
        }

        return jobs.DistinctBy(job => job.ExternalId).ToList();
    }

    private string BuildUrl(int offset)
    {
        var query = new QueryBuilder
        {
            { "occupation-field", options.Value.OccupationField },
            { "region", options.Value.Region },
            { "municipality", options.Value.Municipalities.Values },
            { "sort", "pubdate-desc" },
            { "limit", PageSize.ToString() },
            { "offset", offset.ToString() }
        };
        return $"search{query}";
    }

    private static Job ToJob(Hit hit) => new()
    {
        ExternalId = hit.Id,
        Title = hit.Headline.Trim(),
        Employer = hit.Employer?.Name ?? "",
        City = hit.WorkplaceAddress?.Municipality,
        Description = hit.Description?.Text ?? "",
        Url = hit.WebpageUrl,
        PublishedAt = new DateTimeOffset(hit.PublicationDate, Stockholm.GetUtcOffset(hit.PublicationDate)).ToUniversalTime(),
        FirstSeenAt = DateTimeOffset.UtcNow
    };

    private record SearchResponse(List<Hit> Hits);

    private record Hit(
        string Id,
        string Headline,
        string WebpageUrl,
        DateTime PublicationDate,
        Employer? Employer,
        Address? WorkplaceAddress,
        Description? Description);

    private record Employer(string? Name);

    private record Address(string? Municipality);

    private record Description(string? Text);
}
