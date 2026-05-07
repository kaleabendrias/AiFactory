using AiFactory.Modules.Engine.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Persistence;

public sealed class EngineDbContext(DbContextOptions<EngineDbContext> options) : DbContext(options)
{
    public DbSet<CoderTask> CoderTasks => Set<CoderTask>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("engine");

        modelBuilder.Entity<CoderTask>(builder =>
        {
            builder.ToTable("coder_tasks");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.WorkItemId).IsRequired();
            builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            builder.Property(x => x.AcceptanceCriteria).HasMaxLength(4000).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
            builder.Property(x => x.OutputPath).HasMaxLength(800);
            builder.Property(x => x.CreatedBy).HasMaxLength(120).IsRequired();
            builder.Property(x => x.CreatedAtUtc).IsRequired();
            builder.Property(x => x.UpdatedAtUtc).IsRequired();

            builder.HasIndex(x => x.Status);
            builder.HasIndex(x => x.CreatedAtUtc);
        });
    }
}
