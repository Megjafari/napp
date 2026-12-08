using Napp.Api;

namespace Napp.Tests;

public class JobFilterTests
{
    [Theory]
    [InlineData("Systemutvecklare .NET", "Vi arbetar med C#.", true)]
    [InlineData("DevOps Engineer", "1-3 years of experience with Docker", true)]
    [InlineData("Backendutvecklare", "Minst 2 års erfarenhet av C#", true)]
    [InlineData("Backendutvecklare", "C# och minst 3 års eftergymnasial utbildning", true)]
    [InlineData("Utvecklare", "C#. Bolaget har funnits i 10 år.", true)]
    [InlineData("Junior Androidutvecklare", "Kotlin", true)]
    [InlineData("LIA hösten 2027", "Kom och lär dig", true)]
    [InlineData("Senior .NET-utvecklare", "C#", false)]
    [InlineData("Erfaren .NET systemutvecklare", "C#", false)]
    [InlineData("Junior IT-projektledare", "Azure", false)]
    [InlineData("Nätverkstekniker", "Azure", false)]
    [InlineData("Utvecklare", "COBOL", false)]
    [InlineData("Backendutvecklare", "Minst fem års erfarenhet av C#", false)]
    [InlineData("Backendutvecklare", "C#, 3–5 års erfarenhet", false)]
    [InlineData("Cloud Developer", "5+ years with Azure", false)]
    public void Keeps_only_relevant_jobs(string title, string description, bool expected)
    {
        var job = new Job { ExternalId = "1", Title = title, Employer = "", Description = description, Url = "" };

        Assert.Equal(expected, JobFilter.IsRelevant(job));
    }
}
