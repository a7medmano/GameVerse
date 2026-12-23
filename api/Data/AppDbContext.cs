using Microsoft.EntityFrameworkCore;
using GameVerse.Api.Models;

namespace GameVerse.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Game> Games => Set<Game>();
    public DbSet<SyncState> SyncStates => Set<SyncState>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var game = modelBuilder.Entity<Game>();
        game.HasKey(g => g.Id);
        game.Property(g => g.Title).HasMaxLength(300).IsRequired();
        game.Property(g => g.Thumbnail).HasMaxLength(500);
        game.Property(g => g.Genre).HasMaxLength(120);
        game.Property(g => g.Platform).HasMaxLength(120);
        game.Property(g => g.Publisher).HasMaxLength(200);
        game.Property(g => g.Developer).HasMaxLength(200);
        game.HasIndex(g => g.Genre);
        game.HasIndex(g => g.Title);

        modelBuilder.Entity<SyncState>().HasKey(s => s.Id);
    }
}
