namespace Napp.Api;

public class StatusChange
{
    public static readonly string[] All = ["applied", "interview", "offer", "rejected"];

    public required string Status { get; set; }
    public DateTimeOffset At { get; set; }
}
