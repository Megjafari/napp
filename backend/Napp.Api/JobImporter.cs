using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class JobImporter(AppDbContext db, JobTechClient client)
{
    public async Task<int> ImportAsync(CancellationToken ct)
    {
        var jobs = (await client.GetJobsAsync(ct)).Where(JobFilter.IsRelevant).ToList();
        var ids = jobs.Select(job => job.ExternalId).ToList();
        var known = await db.Jobs
            .Where(job => ids.Contains(job.ExternalId))
            .Select(job => job.ExternalId)
            .ToHashSetAsync(ct);

        var newJobs = jobs.Where(job => !known.Contains(job.ExternalId)).ToList();
        db.Jobs.AddRange(newJobs);
        await db.SaveChangesAsync(ct);
        return newJobs.Count;
    }
}
