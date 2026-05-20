using System.Text;
using AiFactory.Core.Storage;
using AiFactory.Infra.Ai.Options;
using Microsoft.Extensions.Options;

namespace AiFactory.Infra.Ai.Storage;

public sealed class FileSystemCodeArtifactStore(IOptions<CodeOutputOptions> options) : ICodeArtifactStore
{
    private readonly CodeOutputOptions _options = options.Value;

    public async Task<CodeArtifactWriteResult> WriteArtifactsAsync(CodeArtifactWriteRequest request, CancellationToken ct)
    {
        if (request.Files.Count > _options.MaxFilesPerGeneration)
            throw new InvalidOperationException("Too many files generated.");

        var root = Path.GetFullPath(_options.RootPath);
        var targetRoot = Path.GetFullPath(Path.Combine(root, DateTime.UtcNow.ToString("yyyyMMdd"), request.TaskId));
        Directory.CreateDirectory(targetRoot);

        var written = new List<string>();

        foreach (var file in request.Files)
        {
            var relative = file.RelativePath.Replace('\\', '/').TrimStart('/');
            if (relative.Contains("..", StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid relative path.");

            var extension = Path.GetExtension(relative);
            if (_options.AllowedExtensions.Count > 0 && !_options.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Extension '{extension}' is not allowed.");

            var size = Encoding.UTF8.GetByteCount(file.Content);
            if (size > _options.MaxFileSizeBytes)
                throw new InvalidOperationException($"File '{relative}' exceeds max size.");

            var fullPath = Path.GetFullPath(Path.Combine(targetRoot, relative));
            if (!fullPath.StartsWith(targetRoot, StringComparison.Ordinal))
                throw new InvalidOperationException("Path escapes output root.");

            var folder = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(folder))
                Directory.CreateDirectory(folder);

            if (File.Exists(fullPath) && !_options.AllowOverwrite)
                throw new InvalidOperationException($"File already exists: {relative}");

            await File.WriteAllTextAsync(fullPath, file.Content, ct);
            written.Add(fullPath);
        }

        return new CodeArtifactWriteResult(targetRoot, written);
    }
}
