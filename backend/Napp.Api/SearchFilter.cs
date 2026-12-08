namespace Napp.Api;

public class SearchFilter
{
    public int Id { get; set; }
    public required List<string> Regions { get; set; }
    public bool IncludeRemote { get; set; }
}
