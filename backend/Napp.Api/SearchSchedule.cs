namespace Napp.Api;

public class SearchSchedule
{
    private static readonly TimeZoneInfo Stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");
    private static readonly TimeSpan StartTime = TimeSpan.FromHours(1);

    private readonly Lock sync = new();
    private readonly SemaphoreSlim requests = new(0);

    public bool IsRunning { get; private set; }
    public int Matched { get; private set; }
    public int Total { get; private set; }

    public void SearchNow()
    {
        lock (sync)
        {
            if (IsRunning)
                return;

            IsRunning = true;
            requests.Release();
        }
    }

    public async Task<bool> WaitAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var requested = await requests.WaitAsync(NextNight(now) - now, ct);
        lock (sync)
            IsRunning = true;
        return requested;
    }

    public void Finish()
    {
        lock (sync)
        {
            IsRunning = false;
            Report(0, 0);
        }
    }

    public void Report(int matched, int total)
    {
        Matched = matched;
        Total = total;
    }

    public static DateTimeOffset NextNight(DateTimeOffset now)
    {
        var local = TimeZoneInfo.ConvertTime(now, Stockholm).DateTime;
        var start = local.Date + StartTime;
        if (start <= local)
            start = start.AddDays(1);
        return new DateTimeOffset(start, Stockholm.GetUtcOffset(start));
    }
}
