using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace GameVerse.Api.Tests;

/// <summary>
/// Each test names the failure it would catch. These exist because the query string was passed
/// straight into a search over the table: no length, no control characters, any category.
/// </summary>
public sealed class QueryValidationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public QueryValidationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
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
