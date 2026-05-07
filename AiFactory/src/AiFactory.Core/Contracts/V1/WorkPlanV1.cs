namespace AiFactory.Core.Contracts.V1;

public sealed record WorkPlanV1(
    Guid WorkItemId,
    string Title,
    string Description,
    string Status,
    string CreatedBy,
    DateTimeOffset CreatedAtUtc);
