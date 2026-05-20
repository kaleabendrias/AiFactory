namespace AiFactory.Modules.Projects.Application.Ai;

public sealed class ProjectsAiOptions
{
    public string Model { get; set; } = "llama3.1:8b";
    public int TimeoutSeconds { get; set; } = 180;
    public double Temperature { get; set; } = 0.2;
}
