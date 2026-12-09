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

    public async Task<(List<Job> Jobs, bool IsComplete)> GetJobsAsync(SearchFilter filter, CancellationToken ct)
    {
        var (jobs, isComplete) = await GetJobsAsync(filter.Regions, remote: false, ct);
        if (filter.IncludeRemote && filter.Regions.Count > 0)
        {
            var (remoteJobs, remoteIsComplete) = await GetJobsAsync([], remote: true, ct);
            jobs.AddRange(remoteJobs);
            isComplete &= remoteIsComplete;
        }

        return (jobs.DistinctBy(job => job.ExternalId).ToList(), isComplete);
    }

    private async Task<(List<Job>, bool)> GetJobsAsync(List<string> regions, bool remote, CancellationToken ct)
    {
        var jobs = new List<Job>();

        for (var offset = 0; offset <= MaxOffset; offset += PageSize)
        {
            var response = await http.GetFromJsonAsync<SearchResponse>(BuildUrl(regions, remote, offset), JsonOptions, ct);
            jobs.AddRange(response!.Hits.Select(ToJob));

            if (response.Hits.Count < PageSize)
                return (jobs, true);
        }

        return (jobs, false);
    }

    private string BuildUrl(List<string> regions, bool remote, int offset)
    {
        var query = new QueryBuilder
        {
            { "occupation-field", options.Value.OccupationField },
            { "region", regions },
            { "sort", "pubdate-desc" },
            { "limit", PageSize.ToString() },
            { "offset", offset.ToString() }
        };
        if (remote)
            query.Add("remote", "true");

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
        ApplyUrl = GetWebUrl(hit.ApplicationDetails?.Url),
        ApplyEmail = hit.ApplicationDetails?.Email,
        PublishedAt = new DateTimeOffset(hit.PublicationDate, Stockholm.GetUtcOffset(hit.PublicationDate)).ToUniversalTime(),
        FirstSeenAt = DateTimeOffset.UtcNow
    };

    private static string? GetWebUrl(string? text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var url) && url.Scheme is ("http" or "https") ? url.AbsoluteUri : null;

    private record SearchResponse(List<Hit> Hits);

    private record Hit(
        string Id,
        string Headline,
        string WebpageUrl,
        DateTime PublicationDate,
        Employer? Employer,
        Address? WorkplaceAddress,
        Description? Description,
        ApplicationDetails? ApplicationDetails);

    private record Employer(string? Name);

    private record Address(string? Municipality);

    private record ApplicationDetails(string? Url, string? Email);

    private record Description(string? Text);
}
