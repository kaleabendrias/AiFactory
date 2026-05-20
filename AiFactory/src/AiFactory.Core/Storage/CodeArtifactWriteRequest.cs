namespace AiFactory.Core.Storage;

public sealed record GeneratedFile(string RelativePath, string Content);

public sealed record CodeArtifactWriteRequest(string TaskId, IReadOnlyCollection<GeneratedFile> Files);
