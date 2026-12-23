namespace GameVerse.Api.Models;

/// <summary>
/// One game, as the upstream catalogue described it when we last read it. The id is the catalogue's
/// own, so a re-sync updates the row instead of duplicating it.
/// </summary>
public class Game
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Thumbnail { get; set; }
    public string? ShortDescription { get; set; }
    public string? Description { get; set; }
    public string? Genre { get; set; }
    public string? Platform { get; set; }
    public string? Publisher { get; set; }
    public string? Developer { get; set; }
    public string? ReleaseDate { get; set; }
    public string? Status { get; set; }
    public string? GameUrl { get; set; }
    public string? ProfileUrl { get; set; }
    public DateTimeOffset SyncedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>When the catalogue was last read, so a burst of visitors causes one sync, not hundreds.</summary>
public class SyncState
{
    public int Id { get; set; } = 1;
    public DateTimeOffset LastSyncedAt { get; set; } = DateTimeOffset.MinValue;
    public int GameCount { get; set; }
}
