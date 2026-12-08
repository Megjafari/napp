using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Napp.Api;

namespace Napp.Tests;

public class CvTailorTests
{
    private const string Cv = """
        # Namn

        ## Sammanfattning

        Gammal text.

        ## Kompetenser

        - C#
        - Docker

        ## Projekt

        ### Ett
        - Byggt ett

        ### Två
        - Byggt två

        ### Tre
        - Byggt tre

        ## Utbildning

        - Skola
        """;

    [Fact]
    public async Task Changes_only_the_summary_and_the_order()
    {
        var result = await Tailor("""{ "summary": "Ny\ntext.", "skills": [2, 2, 9], "projects": [3] }""", Cv);

        Assert.Equal("""
            # Namn

            ## Sammanfattning

            Ny text.

            ## Kompetenser

            - Docker
            - C#

            ## Projekt

            ### Tre
            - Byggt tre

            ### Ett
            - Byggt ett

            ### Två
            - Byggt två

            ## Utbildning

            - Skola
            """.ReplaceLineEndings("\n"), result);
    }

    [Fact]
    public async Task Keeps_a_cv_without_known_sections()
    {
        Assert.Equal("# Namn\n\nText", await Tailor("""{ "summary": "Ny", "skills": [1], "projects": [1] }""", "# Namn\n\nText"));
    }

    private static Task<string> Tailor(string answer, string cv)
    {
        var ai = new AiClient(new HttpClient(new FakeAi(answer)), Options.Create(new AiOptions { BaseUrl = "http://ai", Model = "test" }));
        var job = new Job { ExternalId = "1", Title = "Job", Employer = "Example", Description = "C#", Url = "https://example.com" };
        return new CvTailor(ai).TailorAsync(cv, job, CancellationToken.None);
    }

    private class FakeAi(string answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { choices = new[] { new { message = new { content = answer } } } })
            });
    }
}
