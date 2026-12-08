namespace Napp.Api;

public class Profile
{
    public int Id { get; set; }
    public required string Content { get; set; }
    public string Cv { get; set; } = "";
    public DateTimeOffset? UpdatedAt { get; set; }
}
