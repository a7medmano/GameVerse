using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace GameVerse.Api.Tests;

/// <summary>
/// Each test names the failure it would catch, so a red run says what broke rather than "a test failed".
/// </summary>
public sealed class CatalogueTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public CatalogueTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    /// <summary>Protects the health contract the Render health check and the deploy proof both read.</summary>
    [Fact]
    public async Task Health_reports_the_catalogue_and_whether_the_key_is_present()
    {
        var answer = await _client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);

        var body = await answer.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.NotNull(body);
        Assert.True(body!.ContainsKey("games"));
        Assert.True(body.ContainsKey("catalogueKey"));
        Assert.Contains((string)body["catalogueKey"].ToString()!, new[] { "set", "missing" });
    }

    /// <summary>
    /// Protects the contract the navbar depends on: the endpoint serves the catalogue's whole
    /// category list, and every category the navbar renders is in it. The navbar shows six of the
    /// fifty, chosen by the client, so a count assertion here would be testing the wrong layer.
    /// </summary>
    [Fact]
    public async Task Categories_include_every_one_the_navbar_renders()
    {
        var categories = await _client.GetFromJsonAsync<Dictionary<string, string[]>>("/api/games/categories");

        Assert.NotNull(categories);
        Assert.True(categories!.TryGetValue("categories", out var list));
        Assert.NotNull(list);
        foreach (var shown in new[] { "mmorpg", "shooter", "sailing", "permadeath", "superhero", "pixel" })
        {
            Assert.Contains(shown, list!);
        }
    }

    /// <summary>Protects the 404 contract: an unknown path is a problem+json document, not an empty body.</summary>
    [Fact]
    public async Task An_unknown_path_answers_a_problem_json_404()
    {
        var answer = await _client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Equal("application/problem+json", answer.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>Protects routing: a known path with the wrong method is 405 with an Allow header, never 404.</summary>
    [Fact]
    public async Task The_wrong_method_on_a_known_path_answers_405_with_allow()
    {
        var answer = await _client.PostAsync("/api/games", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, answer.StatusCode);
        Assert.True(answer.Content.Headers.Allow.Count > 0);
    }

    /// <summary>
    /// Protects the query path against injection: a title search carrying SQL is answered as a
    /// search, and the catalogue is still there afterwards. If the query were built by concatenation
    /// this test would fail with a 500 on the second call.
    /// </summary>
    [Fact]
    public async Task A_title_search_carrying_sql_is_treated_as_text_and_the_catalogue_survives()
    {
        var hostile = await _client.GetAsync("/api/games?q=%27%3B%20DROP%20TABLE%20Games%3B--");
        Assert.Equal(HttpStatusCode.OK, hostile.StatusCode);

        var after = await _client.GetAsync("/api/games?category=shooter");
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        Assert.Contains("games", await after.Content.ReadAsStringAsync());
    }

    /// <summary>Catches a search that reaches the table whatever its length.</summary>
    [Fact]
    public async Task A_search_longer_than_eighty_characters_is_refused()
    {
        var answer = await _client.GetAsync("/api/games?q=" + new string('a', 200));
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    /// <summary>Catches a category that is not one of the catalogue's own being searched for.</summary>
    [Fact]
    public async Task An_unknown_category_is_refused()
    {
        var answer = await _client.GetAsync("/api/games?category=not-a-category");
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
    }

    /// <summary>Catches validation that refuses the ordinary request it was meant to let through.</summary>
    [Fact]
    public async Task An_ordinary_search_still_answers()
    {
        var answer = await _client.GetAsync("/api/games?q=war&category=shooter");
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }
}
