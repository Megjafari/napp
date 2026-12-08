using System.Text.RegularExpressions;

namespace Napp.Api;

public static class JobFilter
{
    private const string Number = @"(?<!\d)(?<!\d\s*(?:-|–|till|to)\s*)(?:[3-9]|1\d|\b(?:tre|fyra|fem|sex|sju|åtta|tio|three|four|five|six|seven|eight|ten))";
    private const string Years = Number + @"\s*\+?\s*(?:(?:-|–|till|to)\s*\d+\s*\+?\s*)?(?:års?|years?)\b(?!\s+(?:\w+\s+)?(?:\w*utbildning|\w*studier|education))";

    private static readonly Regex Senior = Create(@"\b(?:senior\w*|erfar(?:en|na)|experienced|lead|principal|staff|expert|\w*arkitekt|\w*architect|\w*chef|manager|\w*projektledare|product owner|produktägare)\b");
    private static readonly Regex EarlyCareer = Create(@"\bjunior|\btrainee|\bpraktik|\blia\b|\bintern(?:ship)?\b|\bgraduate|nyexaminerad|nyutexaminerad");
    private static readonly Regex Role = Create(@"utvecklare|developer|programmerare|software engineer|mjukvaruingenjör|systemutveckl|backend|full-?stack|\.net\b|c#|devops|\bsre\b|site reliability|platform engineer|plattform|cloud|moln|kubernetes|azure|\baws\b");
    private static readonly Regex Tech = Create(@"\.net\b|\bc#|azure|kubernetes|docker|devops|typescript|\breact\b|postgres");
    private static readonly Regex TooExperienced = Create($@"(?:minst|at least|minimum(?: of)?)\s+{Years}|{Number}\s*\+\s*(?:års?|years?)\b|{Years}[^.\n]{{0,60}}(?:erfarenhet|experience)");

    public static bool IsRelevant(Job job)
    {
        if (Senior.IsMatch(job.Title))
            return false;

        if (EarlyCareer.IsMatch(job.Title))
            return true;

        return Role.IsMatch(job.Title)
            && Tech.IsMatch($"{job.Title}\n{job.Description}")
            && !TooExperienced.IsMatch(job.Description);
    }

    private static Regex Create(string pattern) => new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
