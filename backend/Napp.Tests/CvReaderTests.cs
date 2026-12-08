using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Napp.Api;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Napp.Tests;

public class CvReaderTests
{
    [Fact]
    public async Task Reads_lines_from_top_to_bottom_without_changing_them()
    {
        var result = await Read("""{ "1": "name", "2": "section", "3": "bullet", "4": "continue", "5": "bullet" }""");

        Assert.Equal("# Test Person\n\n## Skills\n\n- Backend with C# and .NET\n- Docker", result);
    }

    [Fact]
    public async Task Starts_a_new_bullet_after_a_full_stop()
    {
        var result = await Read("""{ "1": "name", "2": "section", "3": "bullet", "4": "continue", "5": "continue" }""", "C# and .NET.");

        Assert.Equal("# Test Person\n\n## Skills\n\n- Backend with C# and .NET.\n- Docker", result);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData(null)]
    public async Task Returns_plain_lines_when_the_ai_fails(string? answer)
    {
        Assert.Equal("Test Person\nSkills\nBackend with\nC# and .NET\nDocker", await Read(answer));
    }

    private static Task<string> Read(string? answer, string line = "C# and .NET")
    {
        var ai = new AiClient(new HttpClient(new FakeAi(answer)), Options.Create(new AiOptions { BaseUrl = "http://ai", Model = "test" }));
        return new CvReader(ai, NullLogger<CvReader>.Instance).ReadAsync(CreatePdf(line), CancellationToken.None);
    }

    private static byte[] CreatePdf(string line)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(PageSize.A4);
        page.AddText("Docker", 12, new PdfPoint(50, 620), font);
        page.AddText("- Backend with", 12, new PdfPoint(50, 660), font);
        page.AddText(line, 12, new PdfPoint(50, 640), font);
        page.AddText("Person", 12, new PdfPoint(120, 700), font);
        page.AddText("Test", 12, new PdfPoint(50, 701), font);
        page.AddText("Skills", 12, new PdfPoint(50, 680), font);
        return builder.Build();
    }

    private class FakeAi(string? answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(answer is null ? HttpStatusCode.InternalServerError : HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content = answer } } } })
            });
    }
}
