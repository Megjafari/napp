using Microsoft.EntityFrameworkCore;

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
}
