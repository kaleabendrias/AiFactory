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
                    format = "json",
                    think = false,
                    options = new
                    {
                        temperature = request.Temperature,
                        num_ctx = 16384,
                        num_predict = -1
                    }
                };

                logger.LogInformation(
                    "Ollama call begin requestId={RequestId} model={Model} attempt={Attempt}",
                    requestId, request.Model, attempt);

                var response = await httpClient.PostAsJsonAsync("/api/generate", payload, cts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    var errBody = await response.Content.ReadAsStringAsync(cts.Token);
                    throw new HttpRequestException(
                        $"Ollama {(int)response.StatusCode} {response.StatusCode}: {Truncate(errBody, 500)}");
                }

                var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cts.Token)
                    ?? throw new InvalidOperationException("Empty Ollama response.");

                if (!doc.RootElement.TryGetProperty("response", out var contentElement))
                    throw new InvalidOperationException("Ollama response missing 'response' field.");

                var content = SanitizeJsonish(contentElement.GetString() ?? string.Empty);

                if (string.IsNullOrWhiteSpace(content))
                    throw new InvalidOperationException("Ollama produced an empty 'response' field.");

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
                    "Ollama call failed requestId={RequestId} model={Model} attempt={Attempt}/{MaxAttempts} latencyMs={LatencyMs} reason={Reason}",
                    requestId, request.Model, attempt, MaxAttempts, stopwatch.ElapsedMilliseconds, ex.Message);

                if (attempt >= MaxAttempts)
                    break;

                var delay = TimeSpan.FromMilliseconds(500 * Math.Pow(2, attempt - 1));
                await Task.Delay(delay, ct);
            }
        }

        logger.LogError(lastError,
            "Ollama call exhausted retries requestId={RequestId} model={Model}",
            requestId, request.Model);
        var reason = lastError?.Message ?? "unknown error";
        throw new InvalidOperationException(
            $"Ollama generation failed after {MaxAttempts} attempts (requestId={requestId}): {reason}", lastError);
    }

    private static string SanitizeJsonish(string raw)
    {
        var s = raw.Trim();

        // strip <think>...</think> blocks from reasoning models
        while (true)
        {
            var openIdx = s.IndexOf("<think>", StringComparison.OrdinalIgnoreCase);
            if (openIdx < 0) break;
            var closeIdx = s.IndexOf("</think>", openIdx, StringComparison.OrdinalIgnoreCase);
            if (closeIdx < 0)
            {
                s = s[..openIdx];
                break;
            }
            s = s[..openIdx] + s[(closeIdx + "</think>".Length)..];
        }
        s = s.Trim();

        // strip ```json fences
        if (s.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = s.IndexOf('\n');
            if (firstNewline > 0) s = s[(firstNewline + 1)..];
            if (s.EndsWith("```", StringComparison.Ordinal))
                s = s[..^3];
            s = s.Trim();
        }

        // extract the outermost balanced JSON object
        var firstBrace = s.IndexOf('{');
        if (firstBrace < 0) return s;

        var depth = 0;
        var inString = false;
        var escape = false;
        var lastBalanced = -1;
        for (var i = firstBrace; i < s.Length; i++)
        {
            var c = s[i];
            if (inString)
            {
                if (escape) { escape = false; continue; }
                if (c == '\\') { escape = true; continue; }
                if (c == '"') inString = false;
                continue;
            }
            if (c == '"') { inString = true; continue; }
            if (c == '{') depth++;
            else if (c == '}')
            {
                depth--;
                if (depth == 0) { lastBalanced = i; break; }
            }
        }

        if (lastBalanced > firstBrace)
            return s.Substring(firstBrace, lastBalanced - firstBrace + 1);

        // truncated payload — close all open braces with strings/arrays balanced
        if (depth > 0)
        {
            var fix = new System.Text.StringBuilder(s[firstBrace..]);
            if (inString) fix.Append('"');
            // close any open arrays
            // simple repair: append }s for remaining depth
            for (var i = 0; i < depth; i++) fix.Append('}');
            return fix.ToString();
        }

        return s;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max] + "…";
}
