namespace AiFactory.Infra.Ai.Options;

public sealed class OllamaOptions
{
    public const string SectionName = "AiAgents:Ollama";
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public int TimeoutSeconds { get; set; } = 180;
    public string ProductManagerModel { get; set; } = "llama3.1:8b";
    public string CoderModel { get; set; } = "qwen2.5-coder:14b";
    public double Temperature { get; set; } = 0.2;
}
