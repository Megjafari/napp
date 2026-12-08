using Napp.Api;

namespace Napp.Tests;

public class SearchScheduleTests
{
    [Theory]
    [InlineData("2026-12-08T15:00:00Z", "2026-12-09T00:00:00Z")]
    [InlineData("2026-12-08T23:30:00Z", "2026-12-09T00:00:00Z")]
    [InlineData("2026-12-09T00:00:00Z", "2026-12-10T00:00:00Z")]
    [InlineData("2026-07-01T12:00:00Z", "2026-07-01T23:00:00Z")]
    public void Runs_at_one_in_the_night_in_Sweden(string now, string expected)
    {
        Assert.Equal(DateTimeOffset.Parse(expected), SearchSchedule.NextNight(DateTimeOffset.Parse(now)));
    }

    [Fact]
    public async Task Search_now_starts_one_search()
    {
        var schedule = new SearchSchedule();
        schedule.SearchNow();
        schedule.SearchNow();

        Assert.True(await schedule.WaitAsync(CancellationToken.None));
        Assert.True(schedule.IsRunning);
        schedule.Finish();
        Assert.False(schedule.IsRunning);

        using var timeout = new CancellationTokenSource(100);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => schedule.WaitAsync(timeout.Token));
    }
}
