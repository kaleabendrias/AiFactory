using System.Net.Http.Json;
using System.Text.Json;
using AiFactory.Core.Ai;
using AiFactory.Infra.Ai.Options;
using Microsoft.Extensions.Options;

namespace AiFactory.Infra.Ai.Ollama;

public sealed class OllamaTextGenerator(HttpClient httpClient, IOptions<OllamaOptions> options) : IAiTextGenerator
{
    private readonly OllamaOptions _options = options.Value;

    public async Task<PromptResult> GenerateAsync(PromptRequest request, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(request.TimeoutSeconds));

        var payload = new
        {
            model = request.Model,
            prompt = $"{request.SystemPrompt}\n\n{request.UserPrompt}",
            stream = false,
            options = new { temperature = request.Temperature }
        };

        var response = await httpClient.PostAsJsonAsync("/api/generate", payload, cts.Token);
        response.EnsureSuccessStatusCode();

        var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cts.Token)
            ?? throw new InvalidOperationException("Empty Ollama response.");

        if (!doc.RootElement.TryGetProperty("response", out var contentElement))
            throw new InvalidOperationException("Ollama response missing 'response'.");

        var content = contentElement.GetString() ?? string.Empty;
        return new PromptResult(content, doc.RootElement.GetRawText());
    }
}
