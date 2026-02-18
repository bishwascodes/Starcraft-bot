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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Match>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.StartTime).IsRequired();
            entity.Property(e => e.Result).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Race).HasMaxLength(50);
            
            // Add indexes for common queries
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.Result);
        });
    }
}
