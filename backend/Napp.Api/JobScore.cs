namespace Napp.Api;

public static class JobScore
{
    public const int GoodMatch = 70;

    private const int MinRequirements = 3;
    private const int MaxSeniorScore = 30;

    public static int? Calculate(IReadOnlyCollection<JobRequirement> requirements, bool isSenior)
    {
        if (requirements.Count < MinRequirements)
            return null;

        var total = requirements.Sum(Weight);
        var met = requirements.Where(requirement => requirement.ProfileLine != null).Sum(Weight);
        var score = 100 * met / total;
        return isSenior ? Math.Min(score, MaxSeniorScore) : score;
    }

    private static int Weight(JobRequirement requirement) => requirement.IsRequired ? 2 : 1;
}
