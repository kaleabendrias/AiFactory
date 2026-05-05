using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Persistence;

public sealed class EngineDbContext(DbContextOptions<EngineDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("engine");
    }
}
