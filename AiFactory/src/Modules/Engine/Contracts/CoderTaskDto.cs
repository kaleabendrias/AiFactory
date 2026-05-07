namespace AiFactory.Modules.Engine.Contracts;

public sealed record CoderTaskDto(
    Guid Id,
    string Title,
    string Description,
    string AcceptanceCriteria,
    string Status,
    string? OutputPath,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);
