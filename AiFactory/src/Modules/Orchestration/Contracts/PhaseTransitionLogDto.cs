namespace AiFactory.Modules.Orchestration.Contracts;

public sealed record PhaseTransitionLogDto(
    Guid Id,
    Guid PhaseId,
    string OldStatus,
    string NewStatus,
    string ChangedBy,
    DateTimeOffset ChangedAtUtc);
