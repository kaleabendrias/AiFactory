namespace AiFactory.Modules.Engine.Application.Ai;

public sealed class EngineAiOptions
{
    public string Model { get; set; } = "qwen2.5-coder:14b";
    public int TimeoutSeconds { get; set; } = 180;
    public double Temperature { get; set; } = 0.2;
}
