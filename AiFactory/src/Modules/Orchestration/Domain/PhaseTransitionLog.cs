namespace AiFactory.Modules.Orchestration.Domain;

public sealed class PhaseTransitionLog
{
    public Guid Id { get; private set; }
    public Guid PhaseId { get; private set; }
    public string OldStatus { get; private set; } = string.Empty;
    public string NewStatus { get; private set; } = string.Empty;
    public string ChangedBy { get; private set; } = string.Empty;
    public DateTimeOffset ChangedAtUtc { get; private set; }

    private PhaseTransitionLog() { }

    public static PhaseTransitionLog Create(Guid phaseId, string oldStatus, string newStatus, string changedBy)
    {
        return new PhaseTransitionLog
        {
            Id = Guid.NewGuid(),
            PhaseId = phaseId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            ChangedBy = changedBy,
            ChangedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
