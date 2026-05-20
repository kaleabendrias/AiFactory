namespace AiFactory.Core.Ai;

public interface IAiTextGenerator
{
    Task<PromptResult> GenerateAsync(PromptRequest request, CancellationToken ct);
}
