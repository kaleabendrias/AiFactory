using System.Text;

namespace AiFactory.Modules.Orchestration.Pipeline;

/// <summary>
/// Reads the current state of an app's generated codebase so subsequent phases see what
/// already exists and can extend it instead of redoing work from scratch.
/// </summary>
public static class CodebaseSnapshot
{
    private const int MaxFilesInTree = 200;
    private const int MaxInlinedFileBytes = 4_000;
    private const int MaxTotalSnapshotBytes = 24_000;

    private static readonly string[] InlineFileNames =
    {
        "package.json", "pyproject.toml", "Cargo.toml", "go.mod",
        "README.md", "README", "Dockerfile", "tsconfig.json",
        ".env.example", "compose.yaml", "docker-compose.yml"
    };

    public static string BuildOrEmpty(string rootPath)
    {
        if (!Directory.Exists(rootPath)) return string.Empty;

        var allFiles = new List<string>();
        try
        {
            allFiles = Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories).ToList();
        }
        catch
        {
            return string.Empty;
        }

        if (allFiles.Count == 0) return string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine("===== CURRENT CODEBASE (already on disk; extend it) =====");
        sb.AppendLine($"Total files: {allFiles.Count}");
        sb.AppendLine();
        sb.AppendLine("File tree:");

        foreach (var path in allFiles.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).Take(MaxFilesInTree))
        {
            var rel = Path.GetRelativePath(rootPath, path).Replace('\\', '/');
            long size;
            try { size = new FileInfo(path).Length; } catch { size = 0; }
            sb.AppendLine($"  {rel}  ({size} bytes)");
            if (sb.Length > MaxTotalSnapshotBytes) break;
        }

        if (allFiles.Count > MaxFilesInTree)
            sb.AppendLine($"  … {allFiles.Count - MaxFilesInTree} more files truncated");

        sb.AppendLine();
        sb.AppendLine("Key file contents (read-only, for reference):");

        foreach (var path in allFiles)
        {
            if (sb.Length > MaxTotalSnapshotBytes) break;
            var name = Path.GetFileName(path);
            if (!InlineFileNames.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase))) continue;
            try
            {
                var bytes = new FileInfo(path).Length;
                if (bytes > MaxInlinedFileBytes) continue;
                var content = File.ReadAllText(path);
                var rel = Path.GetRelativePath(rootPath, path).Replace('\\', '/');
                sb.AppendLine();
                sb.AppendLine($"--- {rel} ---");
                sb.AppendLine(content);
            }
            catch
            {
                /* ignore unreadable files */
            }
        }

        sb.AppendLine();
        sb.AppendLine("===== END CURRENT CODEBASE =====");
        return sb.ToString();
    }

    public static IReadOnlyList<string> ListAllFiles(string rootPath)
    {
        if (!Directory.Exists(rootPath)) return Array.Empty<string>();
        try
        {
            return Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories).ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }
}
