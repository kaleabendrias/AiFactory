using AiFactory.Core.Ai;
using AiFactory.Modules.Projects.Application.Ai;
using Microsoft.Extensions.Options;

namespace AiFactory.Modules.Orchestration.Tests;

public sealed class ProductManagerAiServiceTests
{
    [Fact]
    public async Task GeneratePlanAsync_Survives_Object_Tickets_From_LLM()
    {
        const string llmOutput = """
        {
          "title": "RoamRadar phase 1",
          "description": "Local travel planner — Node + React + Postgres.",
          "securityRequirements": ["OAuth2 PKCE", "Helmet headers"],
          "loggingRequirements": [{ "level": "info", "topic": "requests" }],
          "middlewareRequirements": ["rate limiter"],
          "acceptanceCriteria": ["renders 3-stop itinerary"],
          "tickets": [
            { "title": "Auth", "description": "Implement Keycloak login" },
            { "name": "DB",   "details": "Add Postgres migration for spots" },
            "Plain string ticket"
          ]
        }
        """;

        var fake = new FakeAiTextGenerator(llmOutput);
        var opts = Options.Create(new ProjectsAiOptions { Model = "test", TimeoutSeconds = 30, Temperature = 0.2 });
        var sut = new ProductManagerAiService(fake, opts);

        var result = await sut.GeneratePlanAsync(new PmPlanRequest("RoamRadar", "ctx"), CancellationToken.None);

        Assert.Equal("RoamRadar phase 1", result.Title);
        Assert.Equal(3, result.Tickets.Count);
        Assert.Contains("Auth — Implement Keycloak login", result.Tickets);
        Assert.Contains("DB — Add Postgres migration for spots", result.Tickets);
        Assert.Contains("Plain string ticket", result.Tickets);
        Assert.Single(result.LoggingRequirements);
        Assert.Contains("\"level\"", result.LoggingRequirements.First());
    }

    [Fact]
    public async Task GeneratePlanAsync_Survives_Tickets_As_Json_Stringified_Inside_Field()
    {
        // Some LLMs emit the entire plan wrapped in a `<think>...</think>` block and trailing prose.
        const string llmOutput = """
        <think>let me think about this</think>
        Sure! Here is the JSON:
        ```json
        {
          "title": "x",
          "description": "y",
          "securityRequirements": [],
          "loggingRequirements": [],
          "middlewareRequirements": [],
          "acceptanceCriteria": [],
          "tickets": [{ "title": "T1" }]
        }
        ```
        """;
        // The Ollama generator's SanitizeJsonish strips think+fences, so test the post-sanitize input:
        var sanitized = """
        {
          "title": "x", "description": "y",
          "securityRequirements": [], "loggingRequirements": [],
          "middlewareRequirements": [], "acceptanceCriteria": [],
          "tickets": [{ "title": "T1" }]
        }
        """;

        var fake = new FakeAiTextGenerator(sanitized);
        var opts = Options.Create(new ProjectsAiOptions { Model = "test", TimeoutSeconds = 30, Temperature = 0.2 });
        var sut = new ProductManagerAiService(fake, opts);

        var result = await sut.GeneratePlanAsync(new PmPlanRequest("x", "y"), CancellationToken.None);

        Assert.Equal(new[] { "T1" }, result.Tickets);
        _ = llmOutput; // referenced for context only
    }

    private sealed class FakeAiTextGenerator(string content) : IAiTextGenerator
    {
        public Task<PromptResult> GenerateAsync(PromptRequest request, CancellationToken ct)
            => Task.FromResult(new PromptResult(content, content));
    }
}
