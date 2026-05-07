namespace AiFactory.Core.Contracts.V1;

public sealed record ValidationReportV1(
    Guid ValidationRunId,
    Guid CoderTaskId,
    string Status,
    string Summary,
    DateTimeOffset CreatedAtUtc);
