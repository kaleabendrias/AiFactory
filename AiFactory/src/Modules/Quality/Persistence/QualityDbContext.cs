using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Quality.Persistence;

public sealed class QualityDbContext(DbContextOptions<QualityDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("quality");
    }
}
