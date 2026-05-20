using AiFactory.Modules.Projects.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Projects.Persistence;

public sealed class ProjectsDbContext(DbContextOptions<ProjectsDbContext> options) : DbContext(options)
{
    public DbSet<ProductWorkItem> ProductWorkItems => Set<ProductWorkItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("projects");
        modelBuilder.Entity<ProductWorkItem>(builder => {
            builder.ToTable("product_work_items");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
            builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
            builder.Property(x => x.Status).HasMaxLength(40).IsRequired();
            builder.Property(x => x.CreatedBy).HasMaxLength(120).IsRequired();
            builder.Property(x => x.CreatedAtUtc).IsRequired();

            builder.HasIndex(x => x.Status);
            builder.HasIndex(x => x.CreatedAtUtc);
        });
    }
}
