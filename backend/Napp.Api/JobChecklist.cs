using System.Net;

namespace Napp.Api;

public static class JobChecklist
{
    public static string CreateText(IEnumerable<Job> jobs) =>
        "Nya napp! Bocka i de jobb du vill söka.\n\n" + string.Join("\n\n", jobs.Select(CreateLine));

    public static object CreateKeyboard(IEnumerable<Job> jobs) => new
    {
        inline_keyboard = jobs
            .Select((job, index) => CreateButton(
                $"{(job.IsSelected ? "[x]" : "[  ]")} {index + 1}. {Shorten(job.Title, 60)}",
                $"{(job.IsSelected ? "deselect" : "select")}:{job.Id}"))
            .Append(CreateButton("Förbered valda", "prepare"))
    };

    private static object[] CreateButton(string text, string data) => [new { text, callback_data = data }];

    private static string CreateLine(Job job, int index)
    {
        var score = job.MatchScore is { } value ? $"{value} % · " : "";
        var missing = string.Join(", ", job.Requirements.Where(requirement => requirement.ProfileLine == null).Select(requirement => requirement.Name));
        var lines = new[]
        {
            $"{index + 1}. {score}<a href=\"{Encode(job.Url)}\">{Encode(Shorten(job.Title, 100))}</a>",
            Encode(Shorten(string.Join(" · ", new[] { job.Employer, job.City }.Where(text => !string.IsNullOrEmpty(text))), 80)),
            missing.Length > 0 ? $"Saknar: {Encode(Shorten(missing, 100))}" : ""
        };
        return string.Join('\n', lines.Where(line => line.Length > 0));
    }

    private static string Shorten(string text, int length) => text.Length > length ? $"{text[..(length - 1)]}…" : text;

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}
