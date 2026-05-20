namespace AiFactory.Infra.Ai.Options;

public sealed class CodeOutputOptions
{
    public const string SectionName = "AiAgents:CodeOutput";
    public string RootPath { get; set; } = "/tmp/aifactory-generated-code";
    public bool AllowOverwrite { get; set; }
    public int MaxFilesPerGeneration { get; set; } = 100;
    public int MaxFileSizeBytes { get; set; } = 524288;
    public List<string> AllowedExtensions { get; set; } = new();
}
