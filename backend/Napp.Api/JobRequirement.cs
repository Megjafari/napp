namespace Napp.Api;

public class JobRequirement
{
    public required string Name { get; set; }
    public required string Quote { get; set; }
    public bool IsRequired { get; set; }
    public string? ProfileLine { get; set; }
}
