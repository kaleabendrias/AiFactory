namespace AiFactory.Modules.Orchestration.Contracts;

public sealed record DeliveryPhaseDto(
    Guid Id,
    Guid AppIdeaId,
    int PhaseNumber,
    string Title,
    string PmPlan,
    string Status,
    string? CoderBuildSummary,
    bool CoderBuildPassed,
    int? QaScore,
    string? QaFindings,
    string? NeedsFixBy,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
