using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;

namespace AiFactory.Modules.Orchestration.Services;

public sealed class PhaseTransitionAuditService(OrchestrationDbContext dbContext) : IPhaseTransitionAuditService
{
    public async Task LogAsync(Guid phaseId, string oldStatus, string newStatus, string changedBy, CancellationToken ct)
    {
        if (string.Equals(oldStatus, newStatus, StringComparison.Ordinal))
            return;

        dbContext.PhaseTransitionLogs.Add(PhaseTransitionLog.Create(phaseId, oldStatus, newStatus, changedBy));
        await dbContext.SaveChangesAsync(ct);
    }
}
