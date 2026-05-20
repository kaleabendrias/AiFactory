namespace AiFactory.Core.Ai;

public sealed record PromptRequest(
    string Model,
    string SystemPrompt,
    string UserPrompt,
    int TimeoutSeconds,
    double Temperature);
