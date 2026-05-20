namespace AiFactory.Modules.Engine.Application.Ai;

public interface ICodeGenerationAiService
{
    Task<CoderGenerationResult> GenerateArtifactsAsync(string taskSummary, CancellationToken ct);
}
