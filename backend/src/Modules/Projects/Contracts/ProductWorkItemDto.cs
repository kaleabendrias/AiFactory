namespace AiFactory.Modules.Projects.Contracts;

public sealed record ProductWorkItemDto
(
    Guid Id,
    string Title,
    string Description,
    string Status,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc
);
