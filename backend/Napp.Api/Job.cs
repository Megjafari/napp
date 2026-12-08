namespace Napp.Api;

public class Job
{
    public int Id { get; set; }
    public required string ExternalId { get; set; }
    public required string Title { get; set; }
    public required string Employer { get; set; }
    public string? City { get; set; }
    public required string Description { get; set; }
    public required string Url { get; set; }
    public string? ApplyUrl { get; set; }
    public string? ApplyEmail { get; set; }
    public DateTimeOffset? AppliedAt { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSelected { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset? NotifiedAt { get; set; }
    public DateTimeOffset? LetterRequestedAt { get; set; }
    public string? Letter { get; set; }
    public string? Cv { get; set; }
    public DateTimeOffset? MatchedAt { get; set; }
    public int? MatchScore { get; set; }
    public string? SeniorQuote { get; set; }
    public List<JobRequirement> Requirements { get; set; } = [];
}
