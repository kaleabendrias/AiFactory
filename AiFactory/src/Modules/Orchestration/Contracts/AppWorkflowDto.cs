namespace AiFactory.Modules.Orchestration.Contracts;

public sealed record AppWorkflowDto(
    AppIdeaDto AppIdea,
    IReadOnlyCollection<DeliveryPhaseDto> Phases);
