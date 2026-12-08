using Napp.Api;

namespace Napp.Tests;

public class JobScoreTests
{
    [Fact]
    public void Required_skills_count_double()
    {
        Assert.Equal(40, JobScore.Calculate([Create(true, true), Create(true, false), Create(false, false)], false));
    }

    [Fact]
    public void Senior_jobs_get_a_low_score()
    {
        Assert.Equal(30, JobScore.Calculate([Create(true, true), Create(true, true), Create(true, true)], true));
    }

    [Fact]
    public void Too_few_requirements_give_no_score()
    {
        Assert.Null(JobScore.Calculate([Create(true, true), Create(true, true)], false));
    }

    private static JobRequirement Create(bool required, bool met) => new()
    {
        Name = "C#",
        Quote = "C#",
        IsRequired = required,
        ProfileLine = met ? "C#" : null
    };
}
