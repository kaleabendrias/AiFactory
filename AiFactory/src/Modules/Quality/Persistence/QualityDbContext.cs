using AiFactory.Modules.Quality.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Quality.Persistence;

public sealed class QualityDbContext(DbContextOptions<QualityDbContext> options) : DbContext(options)
{
    public DbSet<ValidationRun> ValidationRuns => Set<ValidationRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("quality");

        modelBuilder.Entity<ValidationRun>(builder =>
        {
            builder.ToTable("validation_runs");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.CoderTaskId).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
            builder.Property(x => x.Summary).HasMaxLength(4000).IsRequired();
            builder.Property(x => x.CreatedAtUtc).IsRequired();
            builder.HasIndex(x => x.CoderTaskId);
        });
    }
}
