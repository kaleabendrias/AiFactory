namespace AiFactory.Core.Storage;

public sealed record CodeArtifactWriteResult(string RootPath, IReadOnlyCollection<string> WrittenFiles);
