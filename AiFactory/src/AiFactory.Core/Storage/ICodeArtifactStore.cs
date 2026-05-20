namespace AiFactory.Core.Storage;

public interface ICodeArtifactStore
{
    Task<CodeArtifactWriteResult> WriteArtifactsAsync(CodeArtifactWriteRequest request, CancellationToken ct);
}
