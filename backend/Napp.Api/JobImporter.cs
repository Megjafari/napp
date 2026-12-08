using Microsoft.EntityFrameworkCore;

namespace Napp.Api;

public class JobImporter(AppDbContext db, JobTechClient client)
{
    public async Task<int> ImportAsync(CancellationToken ct)
    {
        var filter = await db.SearchFilters.AsNoTracking().SingleAsync(ct);
        var jobs = (await client.GetJobsAsync(filter, ct)).Where(JobFilter.IsRelevant).ToList();
        var ids = jobs.Select(job => job.ExternalId).ToList();
        var known = await db.Jobs
            .Where(job => ids.Contains(job.ExternalId))
            .ToDictionaryAsync(job => job.ExternalId, ct);

        await db.Jobs.ExecuteUpdateAsync(update => update.SetProperty(job => job.IsActive, job => ids.Contains(job.ExternalId)), ct);

        foreach (var job in jobs)
        {
            if (known.TryGetValue(job.ExternalId, out var saved))
                (saved.ApplyUrl, saved.ApplyEmail) = (job.ApplyUrl, job.ApplyEmail);
        }

        var newJobs = jobs.Where(job => !known.ContainsKey(job.ExternalId)).ToList();
        db.Jobs.AddRange(newJobs);
        await db.SaveChangesAsync(ct);
        return newJobs.Count;
    }
}
