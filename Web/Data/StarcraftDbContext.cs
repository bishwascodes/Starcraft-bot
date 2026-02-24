using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Data;

/// <summary>
/// Database context for Starcraft match history
/// </summary>
public class StarcraftDbContext : DbContext
{
    public StarcraftDbContext(DbContextOptions<StarcraftDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Match history records
    /// </summary>
    public DbSet<Match> Matches { get; set; }

    /// <summary>
    /// Game events for match timeline
    /// </summary>
    public DbSet<GameEvent> GameEvents { get; set; }

    /// <summary>
    /// Tech upgrades completed during matches
    /// </summary>
    public DbSet<TechUpgrade> TechUpgrades { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Match>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StartTime).IsRequired();
            entity.Property(e => e.Result).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Race).HasMaxLength(50);
            entity.Property(e => e.Strategy).HasMaxLength(50);

            // Add indexes for common queries
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.Result);
        });

        modelBuilder.Entity<GameEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Timestamp).IsRequired();
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(500);

            // Add indexes
            entity.HasIndex(e => e.MatchId);
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.EventType);

            // Configure relationship
            entity.HasOne(e => e.Match)
                .WithMany(m => m.GameEvents)
                .HasForeignKey(e => e.MatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TechUpgrade>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UpgradeName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CompletionTime).IsRequired();

            // Add indexes
            entity.HasIndex(e => e.MatchId);
            entity.HasIndex(e => e.CompletionTime);

            // Configure relationship
            entity.HasOne(e => e.Match)
                .WithMany()
                .HasForeignKey(e => e.MatchId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
