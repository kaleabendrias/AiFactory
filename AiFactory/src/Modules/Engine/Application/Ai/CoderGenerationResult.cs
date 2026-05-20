using AiFactory.Core.Storage;

namespace AiFactory.Modules.Engine.Application.Ai;

public sealed record CoderGenerationResult(
    IReadOnlyCollection<GeneratedFile> Files,
    IReadOnlyCollection<string>? Notes,
    IReadOnlyCollection<string>? Assumptions);
