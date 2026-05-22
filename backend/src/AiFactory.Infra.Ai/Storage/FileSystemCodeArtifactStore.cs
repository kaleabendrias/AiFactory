using System.Text;
using AiFactory.Core.Storage;
using AiFactory.Infra.Ai.Options;
using Microsoft.Extensions.Options;

namespace AiFactory.Infra.Ai.Storage;

public sealed class FileSystemCodeArtifactStore(IOptions<CodeOutputOptions> options) : ICodeArtifactStore
{
    private readonly CodeOutputOptions _options = options.Value;

    private static readonly HashSet<string> AllowedExtensionlessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Dockerfile", "Containerfile", "Makefile", "Rakefile", "Gemfile",
        "Procfile", "Vagrantfile", "Jenkinsfile", "CODEOWNERS",
        "LICENSE", "NOTICE", "README", "CHANGELOG", "AUTHORS", "CONTRIBUTORS",
        ".gitignore", ".gitattributes", ".editorconfig", ".dockerignore",
        ".npmrc", ".nvmrc", ".prettierrc", ".eslintrc", ".babelrc", ".env"
    };

    public async Task<CodeArtifactWriteResult> WriteArtifactsAsync(CodeArtifactWriteRequest request, CancellationToken ct)
    {
        if (request.Files.Count > _options.MaxFilesPerGeneration)
            throw new InvalidOperationException("Too many files generated.");

        var root = Path.GetFullPath(_options.RootPath);
        // taskId may include slashes ("appSlug/phase-1") to keep all phases under one app directory.
        var safeTaskPath = request.TaskId.Replace('\\', '/').TrimStart('/');
        if (safeTaskPath.Contains("..", StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid task id.");

        var targetRoot = Path.GetFullPath(Path.Combine(root, safeTaskPath));
        if (!targetRoot.StartsWith(root, StringComparison.Ordinal))
            throw new InvalidOperationException("Task id escapes output root.");
        Directory.CreateDirectory(targetRoot);

        var written = new List<string>();

        foreach (var file in request.Files)
        {
            var relative = file.RelativePath.Replace('\\', '/').TrimStart('/');
            if (relative.Contains("..", StringComparison.Ordinal))
                throw new InvalidOperationException("Invalid relative path.");

            var extension = Path.GetExtension(relative);
            var fileName = Path.GetFileName(relative);
            var extensionAllowed =
                _options.AllowedExtensions.Count == 0 ||
                _options.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase) ||
                (string.IsNullOrEmpty(extension) && AllowedExtensionlessNames.Contains(fileName));

            if (!extensionAllowed)
                throw new InvalidOperationException($"File '{relative}' has disallowed extension '{extension}'.");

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
