using Microsoft.EntityFrameworkCore;
using Napp.Api;

namespace Napp.Tests;

public class JobTests : DatabaseTest
{
    [Fact]
    public async Task Same_job_cannot_be_saved_twice()
    {
        Db.Jobs.Add(CreateJob());
        await Db.SaveChangesAsync();
        Db.Jobs.Add(CreateJob());

        await Assert.ThrowsAsync<DbUpdateException>(() => Db.SaveChangesAsync());
        Assert.Equal(1, await Db.Jobs.CountAsync());
    }

    [Fact]
    public void Keeps_the_history_of_an_application()
    {
        var job = new Job { ExternalId = "1", Title = "Job", Employer = "Example", Description = "C#", Url = "https://example.com" };
        var applied = DateTimeOffset.Parse("2026-12-01T10:00:00Z");
        var interview = DateTimeOffset.Parse("2026-12-05T10:00:00Z");

        job.SetStatus("applied", applied);
        job.SetStatus("applied", interview);
        job.SetStatus("interview", interview);

        Assert.Equal("interview", job.Status);
        Assert.Equal(applied, job.AppliedAt);
        Assert.Equal(["applied", "interview"], job.StatusHistory.Select(change => change.Status));

        job.SetStatus(null, interview);

        Assert.Null(job.Status);
        Assert.Null(job.AppliedAt);
        Assert.Empty(job.StatusHistory);
    }
}
