namespace AiFactory.Modules.Orchestration.Contracts;

public sealed record AppIdeaDto(
    Guid Id,
    string Name,
    string GeneralIdea,
    DateTimeOffset CreatedAtUtc);
