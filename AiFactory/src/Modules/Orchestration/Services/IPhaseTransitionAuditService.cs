namespace AiFactory.Modules.Orchestration.Services;

public interface IPhaseTransitionAuditService
{
    Task LogAsync(Guid phaseId, string oldStatus, string newStatus, string changedBy, CancellationToken ct);
}
