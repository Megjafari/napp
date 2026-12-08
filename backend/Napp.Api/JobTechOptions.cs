namespace Napp.Api;

public class JobTechOptions
{
    public string OccupationField { get; set; } = "";
    public string Region { get; set; } = "";
    public Dictionary<string, string> Municipalities { get; set; } = [];
}
