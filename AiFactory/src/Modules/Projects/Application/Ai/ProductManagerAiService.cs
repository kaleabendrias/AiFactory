using System.Text.Json;
using AiFactory.Core.Ai;
using Microsoft.Extensions.Options;

namespace AiFactory.Modules.Projects.Application.Ai;

public sealed class ProductManagerAiService(
    IAiTextGenerator generator,
    IOptions<ProjectsAiOptions> options) : IProductManagerAiService
{
    private readonly ProjectsAiOptions _options = options.Value;

    public async Task<PmPlanResponse> GeneratePlanAsync(PmPlanRequest request, CancellationToken ct)
    {
        var systemPrompt = """
You are a senior product manager for a .NET modular monolith.
Output strict JSON only.
Include security, logging, middleware requirements, acceptance criteria, and tickets.
""";

        var userPrompt = $"""
Feature: {request.FeatureName}
Context: {request.Context}

Return JSON fields:
- title
- description
- securityRequirements[]
- loggingRequirements[]
- middlewareRequirements[]
- acceptanceCriteria[]
- tickets[]
""";

        var response = await generator.GenerateAsync(
            new PromptRequest(_options.Model, systemPrompt, userPrompt, _options.TimeoutSeconds, _options.Temperature),
            ct);

        return JsonSerializer.Deserialize<PmPlanResponse>(response.Content,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid PM JSON response.");
    }
}
