using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace GameVerse.Api.Services;

/// <summary>The catalogue's shape, trimmed to the fields this site shows.</summary>
public record RemoteGame(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("title")] string? Title,
    [property: JsonPropertyName("thumbnail")] string? Thumbnail,
    [property: JsonPropertyName("short_description")] string? ShortDescription,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("genre")] string? Genre,
    [property: JsonPropertyName("platform")] string? Platform,
    [property: JsonPropertyName("publisher")] string? Publisher,
    [property: JsonPropertyName("developer")] string? Developer,
    [property: JsonPropertyName("release_date")] string? ReleaseDate,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("game_url")] string? GameUrl,
    [property: JsonPropertyName("freetogame_profile_url")] string? ProfileUrl);

public class RapidApiOptions
{
    public string Key { get; init; } = string.Empty;
    public string Host { get; init; } = "free-to-play-games-database.p.rapidapi.com";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Key);

    public static RapidApiOptions FromEnvironment()
    {
        // The key the browser used to carry. It lives here now, read once at startup, and never
        // leaves the server: the page asks this API, not the catalogue.
        var key = Environment.GetEnvironmentVariable("RAPIDAPI_KEY") ?? string.Empty;
        var host = Environment.GetEnvironmentVariable("RAPIDAPI_HOST") ?? "free-to-play-games-database.p.rapidapi.com";
        return new RapidApiOptions { Key = key, Host = host };
    }
}

public class RapidApiClient(HttpClient http, RapidApiOptions options, ILogger<RapidApiClient> logger)
{
    public async Task<List<RemoteGame>> GetGamesAsync(string? category, CancellationToken ct)
    {
        var path = string.IsNullOrWhiteSpace(category)
            ? "api/games"
            : $"api/games?category={Uri.EscapeDataString(category)}";
        return await GetAsync<List<RemoteGame>>(path, ct) ?? [];
    }

    public Task<RemoteGame?> GetGameAsync(int id, CancellationToken ct) =>
        GetAsync<RemoteGame>($"api/game?id={id}", ct);

    private async Task<T?> GetAsync<T>(string path, CancellationToken ct) where T : class
    {
        if (!options.IsConfigured)
        {
            logger.LogWarning("RAPIDAPI_KEY is not set; the catalogue cannot be read");
            return null;
        }
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://{options.Host}/{path}");
        request.Headers.Add("x-rapidapi-key", options.Key);
        request.Headers.Add("x-rapidapi-host", options.Host);
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Catalogue answered {Status} for {Path}", (int)response.StatusCode, path);
            return null;
        }
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }
}
