namespace AiFactory.Modules.Projects.Application.Ai;

public sealed record PmPlanRequest(string FeatureName, string Context);

public sealed record PmPlanResponse(
    string Title,
    string Description,
    IReadOnlyCollection<string> SecurityRequirements,
    IReadOnlyCollection<string> LoggingRequirements,
    IReadOnlyCollection<string> MiddlewareRequirements,
    IReadOnlyCollection<string> AcceptanceCriteria,
    IReadOnlyCollection<string> Tickets);
