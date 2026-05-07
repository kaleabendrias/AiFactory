namespace AiFactory.Core.Contracts.V1;

public sealed record CodingTaskV1(
    Guid CoderTaskId,
    Guid WorkItemId,
    string Title,
    string Description,
    string AcceptanceCriteria,
    string Status,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc);
