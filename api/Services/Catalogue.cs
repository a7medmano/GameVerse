using GameVerse.Api.Data;
using GameVerse.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GameVerse.Api.Services;

/// <summary>
/// Keeps the games table in step with the catalogue. A visitor never waits on the upstream API for a
/// game we already have; a sync runs at most once per <see cref="FreshFor"/>, and a failure leaves the
/// rows we have in place rather than emptying the page.
/// </summary>
public class Catalogue(AppDbContext db, RapidApiClient client, ILogger<Catalogue> logger)
{
    public static readonly TimeSpan FreshFor = TimeSpan.FromHours(6);
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<bool> SyncIfStaleAsync(CancellationToken ct)
    {
        var state = await db.SyncStates.AsNoTracking().FirstOrDefaultAsync(ct);
        if (state is not null && DateTimeOffset.UtcNow - state.LastSyncedAt < FreshFor) return false;
        return await SyncAsync(ct);
    }

    public async Task<bool> SyncAsync(CancellationToken ct)
    {
        // One sync at a time: a hundred visitors arriving together must not become a hundred calls.
        if (!await Gate.WaitAsync(0, ct)) return false;
        try
        {
            var remote = await client.GetGamesAsync(null, ct);
            if (remote.Count == 0) return false;

            var ids = remote.Select(g => g.Id).ToHashSet();
            var existing = await db.Games.Where(g => ids.Contains(g.Id)).ToDictionaryAsync(g => g.Id, ct);
            foreach (var item in remote)
            {
                if (!existing.TryGetValue(item.Id, out var game))
                {
                    game = new Game { Id = item.Id };
                    db.Games.Add(game);
                }
                game.Title = item.Title ?? game.Title;
                game.Thumbnail = item.Thumbnail;
                game.ShortDescription = item.ShortDescription;
                game.Description = item.Description ?? game.Description;
                game.Genre = item.Genre;
                game.Platform = item.Platform;
                game.Publisher = item.Publisher;
                game.Developer = item.Developer;
                game.ReleaseDate = item.ReleaseDate;
                game.Status = item.Status ?? game.Status;
                game.GameUrl = item.GameUrl;
                game.ProfileUrl = item.ProfileUrl;
                game.SyncedAt = DateTimeOffset.UtcNow;
            }

            var state = await db.SyncStates.FirstOrDefaultAsync(ct);
            if (state is null)
            {
                state = new SyncState();
                db.SyncStates.Add(state);
            }
            state.LastSyncedAt = DateTimeOffset.UtcNow;
            state.GameCount = await db.Games.CountAsync(ct);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Catalogue synced: {Count} games", remote.Count);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Catalogue sync failed; serving what we already have");
            return false;
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Reads one game, fetching it once if the list sync has not seen it.</summary>
    public async Task<Game?> GetGameAsync(int id, CancellationToken ct)
    {
        var game = await db.Games.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        // The list endpoint carries no long description, so the first look at a game's own page fills
        // it in and keeps it; after that the detail is served from our table like everything else.
        if (game is not null && !string.IsNullOrWhiteSpace(game.Description)) return game;

        var remote = await client.GetGameAsync(id, ct);
        if (remote is null) return game;

        if (game is not null)
        {
            var tracked = await db.Games.FirstAsync(g => g.Id == id, ct);
            tracked.Description = remote.Description ?? tracked.Description;
            tracked.ShortDescription = remote.ShortDescription ?? tracked.ShortDescription;
            tracked.Genre = remote.Genre ?? tracked.Genre;
            tracked.Platform = remote.Platform ?? tracked.Platform;
            tracked.Publisher = remote.Publisher ?? tracked.Publisher;
            tracked.Developer = remote.Developer ?? tracked.Developer;
            tracked.ReleaseDate = remote.ReleaseDate ?? tracked.ReleaseDate;
            tracked.Status = remote.Status ?? tracked.Status;
            tracked.GameUrl = remote.GameUrl ?? tracked.GameUrl;
            tracked.ProfileUrl = remote.ProfileUrl ?? tracked.ProfileUrl;
            tracked.SyncedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return tracked;
        }

        return new Game
        {
            Id = remote.Id,
            Title = remote.Title ?? string.Empty,
            Thumbnail = remote.Thumbnail,
            ShortDescription = remote.ShortDescription,
            Description = remote.Description,
            Genre = remote.Genre,
            Platform = remote.Platform,
            Publisher = remote.Publisher,
            Developer = remote.Developer,
            ReleaseDate = remote.ReleaseDate,
            Status = remote.Status,
            GameUrl = remote.GameUrl,
            ProfileUrl = remote.ProfileUrl
        };
    }
}
