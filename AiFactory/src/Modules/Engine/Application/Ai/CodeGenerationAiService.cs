using System.Text.Json;
using AiFactory.Core.Ai;
using Microsoft.Extensions.Options;

namespace AiFactory.Modules.Engine.Application.Ai;

public sealed class CodeGenerationAiService(
    IAiTextGenerator generator,
    IOptions<EngineAiOptions> options) : ICodeGenerationAiService
{
    private readonly EngineAiOptions _options = options.Value;

    public async Task<CoderGenerationResult> GenerateArtifactsAsync(string taskSummary, CancellationToken ct)
    {
        var systemPrompt = """
You are a backend coder for a .NET modular monolith.
Output strict JSON only.
Respect security, middleware, logging, validation, and module boundaries.
""";

        var userPrompt = $"""
Task:
{taskSummary}

Return JSON:
- files[] with fields relativePath and content
- notes[]
- assumptions[]
""";

        var response = await generator.GenerateAsync(
            new PromptRequest(_options.Model, systemPrompt, userPrompt, _options.TimeoutSeconds, _options.Temperature),
            ct);

        return JsonSerializer.Deserialize<CoderGenerationResult>(response.Content,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid coder JSON response.");
    }
}
