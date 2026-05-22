namespace AiFactory.Modules.Orchestration.Pipeline;

public sealed record BuildJobRequest(Guid AppIdeaId, Guid InitialPhaseId, string TriggeredBy);
