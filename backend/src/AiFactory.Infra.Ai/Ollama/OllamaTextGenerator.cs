using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using AiFactory.Core.Ai;
using AiFactory.Infra.Ai.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiFactory.Infra.Ai.Ollama;

public sealed class OllamaTextGenerator(
    HttpClient httpClient,
    IOptions<OllamaOptions> options,
    ILogger<OllamaTextGenerator> logger) : IAiTextGenerator
{
    private const int MaxAttempts = 3;
    private readonly OllamaOptions _options = options.Value;

    public async Task<PromptResult> GenerateAsync(PromptRequest request, CancellationToken ct)
    {
        var requestId = Guid.NewGuid().ToString("n");
        var attempt = 0;
        Exception? lastError = null;

        while (attempt < MaxAttempts)
        {
            attempt++;
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(request.TimeoutSeconds));

            var stopwatch = Stopwatch.StartNew();
            try
            {
                var payload = new
                {
                    model = request.Model,
                    prompt = $"{request.SystemPrompt}\n\n{request.UserPrompt}",
                    stream = false,
                    options = new { temperature = request.Temperature }
                };

                logger.LogInformation(
                    "Ollama call begin requestId={RequestId} model={Model} attempt={Attempt}",
                    requestId, request.Model, attempt);

                var response = await httpClient.PostAsJsonAsync("/api/generate", payload, cts.Token);
                response.EnsureSuccessStatusCode();

                var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cts.Token)
                    ?? throw new InvalidOperationException("Empty Ollama response.");

                if (!doc.RootElement.TryGetProperty("response", out var contentElement))
                    throw new InvalidOperationException("Ollama response missing 'response'.");

                var content = contentElement.GetString() ?? string.Empty;
                logger.LogInformation(
                    "Ollama call ok requestId={RequestId} model={Model} attempt={Attempt} latencyMs={LatencyMs} bytes={Bytes}",
                    requestId, request.Model, attempt, stopwatch.ElapsedMilliseconds, content.Length);

                return new PromptResult(content, doc.RootElement.GetRawText());
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                lastError = ex;
                logger.LogWarning(ex,
                    "Ollama call failed requestId={RequestId} model={Model} attempt={Attempt}/{MaxAttempts} latencyMs={LatencyMs}",
                    requestId, request.Model, attempt, MaxAttempts, stopwatch.ElapsedMilliseconds);

                if (attempt >= MaxAttempts)
                    break;

                var delay = TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt - 1));
                await Task.Delay(delay, ct);
            }
        }

        logger.LogError(lastError,
            "Ollama call exhausted retries requestId={RequestId} model={Model}",
            requestId, request.Model);
        throw new InvalidOperationException(
            $"Ollama generation failed after {MaxAttempts} attempts (requestId={requestId}).", lastError);
    }
}
