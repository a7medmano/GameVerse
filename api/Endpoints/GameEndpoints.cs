using GameVerse.Api.Data;
using GameVerse.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace GameVerse.Api.Endpoints;

public static class GameEndpoints
{
    private static readonly string[] Categories =
        ["mmorpg", "shooter", "strategy", "moba", "racing", "sports", "social", "sandbox", "open-world", "survival", "pvp", "pve", "pixel", "voxel", "zombie", "turn-based", "first-person", "third-person", "top-down", "tank", "space", "sailing", "side-scroller", "superhero", "permadeath", "card", "battle-royale", "mmo", "mmofps", "mmotps", "3d", "2d", "anime", "fantasy", "sci-fi", "fighting", "action-rpg", "action", "military", "martial-arts", "flight", "low-spec", "tower-defense", "horror", "mmoarpg", "platformer", "puzzle", "battle", "roguelike", "realistic"];

    public static IEndpointRouteBuilder MapGameEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/games").WithTags("Games");

        group.MapGet("/", async (string? category, string? q, AppDbContext db, Catalogue catalogue, CancellationToken ct) =>
        {
            // The query string is the only thing a caller controls here, so it is checked before it
            // costs anything. The catalogue sync used to run first on every request; it now runs only
            // for a request that is going to be answered, which is the difference between a slow site
            // and a dead one on a free instance.
            if (q is not null && (q.Length > 80 || q.Any(char.IsControl)))
                return Results.Problem(
                    title: "Bad request",
                    detail: "A search is at most 80 characters and cannot contain control characters.",
                    statusCode: StatusCodes.Status400BadRequest);

            if (!string.IsNullOrWhiteSpace(category)
                && !Categories.Contains(category, StringComparer.OrdinalIgnoreCase))
                return Results.Problem(
                    title: "Bad request",
                    detail: $"Unknown category '{category}'. The known ones are at /api/games/categories.",
                    statusCode: StatusCodes.Status400BadRequest);

            await catalogue.SyncIfStaleAsync(ct);

            var query = db.Games.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(category))
                query = query.Where(g => g.Genre != null && g.Genre.ToLower().Contains(category.ToLower()));
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(g => g.Title.ToLower().Contains(q.ToLower()));

            var games = await query
                .OrderBy(g => g.Title)
                .Select(g => new
                {
                    id = g.Id,
                    title = g.Title,
                    thumbnail = g.Thumbnail,
                    shortDescription = g.ShortDescription,
                    genre = g.Genre,
                    platform = g.Platform,
                    publisher = g.Publisher,
                    developer = g.Developer,
                    releaseDate = g.ReleaseDate,
                    status = g.Status,
                    gameUrl = g.GameUrl,
                    profileUrl = g.ProfileUrl
                })
                .ToListAsync(ct);

            return Results.Ok(new { count = games.Count, games });
        })
        .WithSummary("Games, optionally by category or a title search")
        .WithDescription("Served from our own table. The catalogue behind it is refreshed at most every six hours, so a page view never waits on it.");

        group.MapGet("/categories", () => Results.Ok(new { categories = Categories }))
            .WithSummary("The categories the navigation offers");

        group.MapGet("/{id:int}", async (int id, Catalogue catalogue, CancellationToken ct) =>
        {
            var game = await catalogue.GetGameAsync(id, ct);
            if (game is null)
                return Results.Problem(title: "Not found",
                    detail: $"No game with id {id}.",
                    statusCode: StatusCodes.Status404NotFound);

            return Results.Ok(new
            {
                id = game.Id,
                title = game.Title,
                thumbnail = game.Thumbnail,
                shortDescription = game.ShortDescription,
                description = game.Description,
                genre = game.Genre,
                platform = game.Platform,
                publisher = game.Publisher,
                developer = game.Developer,
                releaseDate = game.ReleaseDate,
                status = game.Status,
                gameUrl = game.GameUrl,
                profileUrl = game.ProfileUrl
            });
        })
        .WithSummary("One game's full record");

        return app;
    }
}
