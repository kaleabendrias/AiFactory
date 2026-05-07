using AiFactory.Modules.Orchestration.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Persistence;

public sealed class OrchestrationDbContext(DbContextOptions<OrchestrationDbContext> options) : DbContext(options)
{
    public DbSet<AppIdea> AppIdeas => Set<AppIdea>();
    public DbSet<DeliveryPhase> DeliveryPhases => Set<DeliveryPhase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("orchestration");

        modelBuilder.Entity<AppIdea>(builder =>
        {
            builder.ToTable("app_ideas");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
            builder.Property(x => x.GeneralIdea).HasMaxLength(12000).IsRequired();
            builder.Property(x => x.CreatedAtUtc).IsRequired();
        });

        modelBuilder.Entity<DeliveryPhase>(builder =>
        {
            builder.ToTable("delivery_phases");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.AppIdeaId).IsRequired();
            builder.Property(x => x.PhaseNumber).IsRequired();
            builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
            builder.Property(x => x.PmPlan).HasMaxLength(12000).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
            builder.Property(x => x.CoderBuildSummary).HasMaxLength(4000);
            builder.Property(x => x.QaFindings).HasMaxLength(4000);
            builder.Property(x => x.NeedsFixBy).HasMaxLength(20);
            builder.Property(x => x.CreatedAtUtc).IsRequired();
            builder.Property(x => x.UpdatedAtUtc).IsRequired();

            builder.HasIndex(x => new { x.AppIdeaId, x.PhaseNumber }).IsUnique();
            builder.HasIndex(x => x.Status);
        });
    }
}
