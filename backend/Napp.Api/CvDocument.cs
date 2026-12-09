using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Napp.Api;

public partial class CvDocument
{
    [Key]
    public required string Language { get; set; }
    public string Text { get; set; } = "";
    public string? FileName { get; set; }
    [JsonIgnore]
    public byte[]? File { get; set; }
    [JsonIgnore]
    public string? ContentType { get; set; }

    public static string GetLanguage(string ad)
    {
        var words = Word().Matches(ad.ToLowerInvariant()).Select(match => match.Value).ToList();
        var english = words.Count(word => word is "the" or "and" or "you" or "with" or "to" or "of" or "we" or "are");
        var swedish = words.Count(word => word is "och" or "att" or "du" or "med" or "som" or "är" or "vi" or "för" or "på");
        return english > swedish ? "en" : "sv";
    }

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();
}
