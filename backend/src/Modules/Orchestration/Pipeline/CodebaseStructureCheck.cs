using System.Text.Json;
using System.Text.RegularExpressions;

namespace AiFactory.Modules.Orchestration.Pipeline;

/// <summary>
/// Deterministic, content-based QA: inspects what the Coder actually wrote and
/// produces a 0-100 score plus human-readable findings.
///
/// Scoring weights (sum 100):
///   manifest (10) · README (8) · .gitignore (4) · tests (12) · ≥5 files (8)
///   dir separation (8) · no single file dominates (10) · backend layered (10)
///   entrypoint slim (8) · frontend present when expected (12) · frontend quality (10)
/// </summary>
public static class CodebaseStructureCheck
{
    private const int MaxFrontendFilesToScan = 80;
    private const int MaxBytesPerScannedFile = 64 * 1024;

    private static readonly string[] ManifestNames = {
        "package.json", "pyproject.toml", "requirements.txt", "Pipfile",
        "Cargo.toml", "go.mod", "Gemfile", "composer.json",
        "build.gradle", "build.gradle.kts", "pom.xml",
        "*.csproj", "*.fsproj", "*.sln"
    };

    /// <summary>
    /// Packages that bundle their own TypeScript types — adding an `@types/*` entry for
    /// them makes `npm install` fail because those packages are not published on npm.
    /// </summary>
    private static readonly HashSet<string> SelfTypedPackages = new(StringComparer.OrdinalIgnoreCase)
    {
        "helmet", "dotenv", "morgan", "winston", "pino", "zod", "yup", "joi", "axios",
        "drizzle-orm", "@prisma/client", "prisma", "mongoose", "sequelize", "knex",
        "ioredis", "sharp", "commander", "bcrypt", "tsx", "vite", "next"
    };

    /// <summary>
    /// Allow-list of files/folders permitted at the repo root in a backend/frontend monorepo.
    /// </summary>
    private static readonly HashSet<string> AllowedRootEntries = new(StringComparer.OrdinalIgnoreCase)
    {
        "backend", "frontend", "infra", "docs", "scripts", ".github",
        "README.md", "README", "LICENSE", "NOTICE", "CHANGELOG.md", "CHANGELOG",
        ".gitignore", ".gitattributes", ".editorconfig", ".dockerignore",
        "docker-compose.yml", "docker-compose.yaml", "compose.yaml",
        "package.json", "pnpm-workspace.yaml", "turbo.json",
        ".env.example", "Makefile"
    };

    public sealed record Report(int Score, string Findings, IReadOnlyList<string> Issues);

    public static Report Inspect(
        IReadOnlyCollection<string> absoluteFilePaths,
        string rootPath,
        int? phaseNumber = null)
    {
        if (absoluteFilePaths.Count == 0)
            return new Report(0, "No files were produced.", new[] { "no files" });

        var rel = absoluteFilePaths
            .Select(p => Path.GetRelativePath(rootPath, p).Replace('\\', '/'))
            .ToList();

        var issues = new List<string>();
        var score = 0;

        // -- universal hygiene --------------------------------------------------
        if (rel.Any(IsManifest)) score += 10;
        else issues.Add("no project manifest (package.json / pyproject.toml / go.mod / *.csproj / …)");

        if (rel.Any(p => MatchesAny(Path.GetFileName(p), "README.md", "README"))) score += 8;
        else issues.Add("no README");

        if (rel.Any(p => Path.GetFileName(p).Equals(".gitignore", StringComparison.OrdinalIgnoreCase))) score += 4;
        else issues.Add("no .gitignore");

        var hasTests = rel.Any(p => p.Contains("/tests/", StringComparison.OrdinalIgnoreCase)
                                 || p.Contains("/test/", StringComparison.OrdinalIgnoreCase)
                                 || p.Contains("/__tests__/", StringComparison.OrdinalIgnoreCase)
                                 || p.Contains(".test.", StringComparison.OrdinalIgnoreCase)
                                 || p.Contains(".spec.", StringComparison.OrdinalIgnoreCase)
                                 || p.EndsWith("_test.go", StringComparison.OrdinalIgnoreCase));
        if (hasTests) score += 12;
        else issues.Add("no automated tests");

        if (rel.Count >= 5) score += 8;
        else issues.Add($"only {rel.Count} files generated; expected at least 5");

        var distinctDirs = rel
            .Where(p => p.Contains('/'))
            .Select(p => p.Split('/')[0])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        if (distinctDirs >= 3) score += 8;
        else issues.Add($"poor separation: only {distinctDirs} top-level director(y/ies)");

        var sizes = absoluteFilePaths
            .Select(p => { try { return new FileInfo(p).Length; } catch { return 0L; } })
            .ToList();
        var totalBytes = sizes.Sum();
        var biggestFile = sizes.DefaultIfEmpty(0).Max();
        if (totalBytes > 0 && biggestFile < totalBytes * 0.6) score += 10;
        else issues.Add("one file dominates the codebase — concerns are likely not separated");

        // -- backend layered architecture --------------------------------------
        var backendFiles = rel.Where(IsLikelyBackendFile).ToList();
        if (backendFiles.Count == 0)
        {
            score += 10; // no backend files yet; phase may be frontend-only
        }
        else
        {
            var hasRoutesLayer = backendFiles.Any(p =>
                ContainsSegment(p, "routes", "controllers", "handlers", "routers", "api"));
            var hasServiceLayer = backendFiles.Any(p =>
                ContainsSegment(p, "services", "usecases", "domain", "core"));
            if (hasRoutesLayer && hasServiceLayer) score += 10;
            else if (hasRoutesLayer || hasServiceLayer) score += 5;
            else issues.Add("no routes/controllers AND no services/domain layer — anti-pattern");
        }

        // -- backend entrypoint is slim ----------------------------------------
        var entrypoints = absoluteFilePaths.Where(IsEntrypoint).ToList();
        if (entrypoints.Count == 0)
        {
            score += 8;
        }
        else
        {
            var biggestEntry = entrypoints
                .Select(p => { try { return new FileInfo(p).Length; } catch { return 0L; } })
                .Max();
            if (biggestEntry < 4_000) score += 8;
            else issues.Add($"entrypoint is large ({biggestEntry} bytes) — routes or business logic likely inlined");
        }

        // -- frontend presence + quality ---------------------------------------
        var frontendFiles = rel.Where(IsFrontendFile).ToList();
        var frontendExpected = phaseNumber.HasValue && phaseNumber.Value >= 3;

        if (frontendFiles.Count == 0)
        {
            if (frontendExpected)
                issues.Add($"phase {phaseNumber} expected a frontend but none was found under frontend/");
            else
                score += 12; // not expected yet
        }
        else
        {
            score += 12;

            // Quality of the frontend: API client, button states, real wiring.
            var (qScore, qIssues) = InspectFrontendQuality(absoluteFilePaths, rootPath);
            score += qScore;
            issues.AddRange(qIssues);
        }

        // -- monorepo layout enforcement ---------------------------------------
        // Once a frontend/ exists OR backend/ exists, the project is monorepo-style:
        // every backend-source file must live under backend/, every UI file under frontend/.
        var hasBackendDir = rel.Any(p => p.StartsWith("backend/", StringComparison.OrdinalIgnoreCase));
        var hasFrontendDir = rel.Any(p => p.StartsWith("frontend/", StringComparison.OrdinalIgnoreCase));

        if (hasFrontendDir || hasBackendDir)
        {
            // Backend source files that are at the repo root (not under backend/ or frontend/).
            var rogueBackendFiles = rel
                .Where(p => !p.StartsWith("backend/", StringComparison.OrdinalIgnoreCase)
                         && !p.StartsWith("frontend/", StringComparison.OrdinalIgnoreCase)
                         && IsLikelyBackendFile(p))
                .Take(6)
                .ToList();

            if (rogueBackendFiles.Count > 0)
            {
                issues.Add(
                    $"backend code at the repo root: {string.Join(", ", rogueBackendFiles)}. " +
                    "All backend code must live under `backend/`.");
            }
        }

        // -- package.json sanity (fake @types/* entries cause npm install to fail) -----
        foreach (var pkgAbs in absoluteFilePaths.Where(p =>
                     Path.GetFileName(p).Equals("package.json", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var info = new FileInfo(pkgAbs);
                if (info.Length > 256 * 1024) continue;
                using var doc = JsonDocument.Parse(File.ReadAllText(pkgAbs));
                CheckPackageJsonHygiene(doc.RootElement, Path.GetRelativePath(rootPath, pkgAbs), issues);
            }
            catch
            {
                issues.Add($"`{Path.GetRelativePath(rootPath, pkgAbs)}` is not valid JSON");
            }
        }

        // Any package.json hygiene issue is severe enough to push the score down hard.
        if (issues.Any(i => i.Contains("phantom @types/", StringComparison.OrdinalIgnoreCase)))
            score -= 15;
        if (issues.Any(i => i.Contains("missing required script", StringComparison.OrdinalIgnoreCase)))
            score -= 5;
        if (issues.Any(i => i.Contains("backend code at the repo root", StringComparison.OrdinalIgnoreCase)))
            score -= 12;

        score = Math.Clamp(score, 0, 100);

        var findings = issues.Count == 0
            ? $"Structure check passed. {rel.Count} files across {distinctDirs}+ directories."
            : $"Structure check found {issues.Count} issue(s): " + string.Join("; ", issues);

        return new Report(score, findings, issues);
    }

    private static void CheckPackageJsonHygiene(JsonElement root, string relPath, List<string> issues)
    {
        // 1. phantom @types/* entries for self-typed packages.
        foreach (var depField in new[] { "dependencies", "devDependencies", "peerDependencies", "optionalDependencies" })
        {
            if (!root.TryGetProperty(depField, out var deps) || deps.ValueKind != JsonValueKind.Object) continue;
            foreach (var dep in deps.EnumerateObject())
            {
                if (!dep.Name.StartsWith("@types/", StringComparison.OrdinalIgnoreCase)) continue;
                var packageName = dep.Name["@types/".Length..];
                if (SelfTypedPackages.Contains(packageName))
                {
                    issues.Add(
                        $"`{relPath}` contains phantom @types/{packageName}: '{packageName}' ships its own types — npm install will fail");
                }
            }
        }

        // 2. scripts present for runnable Node projects.
        if (root.TryGetProperty("scripts", out var scripts) && scripts.ValueKind == JsonValueKind.Object)
        {
            var names = scripts.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!names.Contains("dev") && !names.Contains("start"))
                issues.Add($"`{relPath}` is missing required script: needs at least one of `dev` or `start`");
        }
        else
        {
            issues.Add($"`{relPath}` has no `scripts` block");
        }
    }

    private static (int Score, List<string> Issues) InspectFrontendQuality(
        IReadOnlyCollection<string> absolutePaths,
        string rootPath)
    {
        var issues = new List<string>();
        var feFiles = absolutePaths
            .Select(p => (Abs: p, Rel: Path.GetRelativePath(rootPath, p).Replace('\\', '/')))
            .Where(x => IsFrontendFile(x.Rel))
            .Take(MaxFrontendFilesToScan)
            .ToList();

        // 1. API client module under frontend/src/lib/api/ or similar.
        var hasApiClient = feFiles.Any(x =>
            x.Rel.Contains("/lib/api", StringComparison.OrdinalIgnoreCase) ||
            x.Rel.Contains("/api/client", StringComparison.OrdinalIgnoreCase) ||
            x.Rel.Contains("/services/api", StringComparison.OrdinalIgnoreCase));

        // 2+3. Open each component-like file, count button/onClick patterns and state markers.
        var totalButtons = 0;
        var totalOnClicks = 0;
        var noopOnClicks = 0;
        var stateMarkers = 0;
        var apiCallSites = 0;
        var componentFilesScanned = 0;

        foreach (var (abs, rel) in feFiles)
        {
            if (!IsComponentLike(rel)) continue;
            string content;
            try
            {
                var info = new FileInfo(abs);
                if (info.Length > MaxBytesPerScannedFile) continue;
                content = File.ReadAllText(abs);
            }
            catch { continue; }

            componentFilesScanned++;
            totalButtons += Regex.Matches(content, "<button\\b", RegexOptions.IgnoreCase).Count;
            totalOnClicks += Regex.Matches(content, "onClick\\s*=", RegexOptions.IgnoreCase).Count;
            noopOnClicks += Regex.Matches(content, @"onClick\s*=\s*\{\s*\(\s*\)\s*=>\s*\{\s*\}\s*\}").Count;
            noopOnClicks += Regex.Matches(content, @"onClick\s*=\s*\{\s*function\s*\(\s*\)\s*\{\s*\}\s*\}").Count;
            stateMarkers += Regex.Matches(content, "disabled\\s*=", RegexOptions.IgnoreCase).Count;
            stateMarkers += Regex.Matches(content, "aria-(busy|disabled|live)\\s*=", RegexOptions.IgnoreCase).Count;
            stateMarkers += Regex.Matches(content, "(isLoading|isPending|isSubmitting|isFetching)\\b").Count;
            apiCallSites += Regex.Matches(content, @"\bfetch\s*\(").Count;
            apiCallSites += Regex.Matches(content, @"\baxios\.").Count;
            apiCallSites += Regex.Matches(content, @"\b(useQuery|useMutation|useSWR)\b").Count;
            apiCallSites += Regex.Matches(content, @"\bapi\s*\.").Count;
        }

        if (componentFilesScanned == 0)
        {
            issues.Add("frontend present but no component files (.tsx/.jsx/.vue/.svelte) to scan");
            return (0, issues);
        }

        var score = 0;
        var maxQualityScore = 10;

        // A) API client module exists
        if (hasApiClient) score += 3;
        else issues.Add("frontend has no api/ client module — every call should go through it");

        // B) No no-op onClick handlers
        if (noopOnClicks == 0) score += 3;
        else issues.Add($"{noopOnClicks} unwired button(s) found (onClick={{() => {{}}}}) — every button must call a backend endpoint");

        // C) Buttons have state attributes
        if (totalButtons == 0 || stateMarkers >= Math.Max(1, totalButtons / 3))
            score += 2;
        else
            issues.Add($"{totalButtons} button(s) but only {stateMarkers} state marker(s) (disabled / aria-busy / isLoading) — most buttons lack loading/disabled states");

        // D) Components actually call APIs
        if (apiCallSites > 0) score += 2;
        else issues.Add("no frontend component calls a backend endpoint (no fetch / axios / useQuery / api.* found)");

        score = Math.Min(score, maxQualityScore);
        return (score, issues);
    }

    private static bool IsManifest(string path)
    {
        var name = Path.GetFileName(path);
        foreach (var pattern in ManifestNames)
        {
            if (pattern.StartsWith("*", StringComparison.Ordinal))
            {
                if (name.EndsWith(pattern[1..], StringComparison.OrdinalIgnoreCase)) return true;
            }
            else if (string.Equals(name, pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsLikelyBackendFile(string rel) =>
        (rel.EndsWith(".js") || rel.EndsWith(".ts") || rel.EndsWith(".py") || rel.EndsWith(".go")
         || rel.EndsWith(".rs") || rel.EndsWith(".java") || rel.EndsWith(".cs") || rel.EndsWith(".rb")
         || rel.EndsWith(".php"))
        && !rel.StartsWith("frontend/", StringComparison.OrdinalIgnoreCase)
        && !rel.StartsWith("web/", StringComparison.OrdinalIgnoreCase)
        && !rel.StartsWith("ui/", StringComparison.OrdinalIgnoreCase)
        && !rel.StartsWith("client/", StringComparison.OrdinalIgnoreCase);

    private static bool IsFrontendFile(string rel)
    {
        if (rel.StartsWith("frontend/", StringComparison.OrdinalIgnoreCase) ||
            rel.StartsWith("web/", StringComparison.OrdinalIgnoreCase) ||
            rel.StartsWith("ui/", StringComparison.OrdinalIgnoreCase) ||
            rel.StartsWith("client/", StringComparison.OrdinalIgnoreCase))
            return true;

        var ext = Path.GetExtension(rel).ToLowerInvariant();
        return ext is ".tsx" or ".jsx" or ".vue" or ".svelte" or ".html" or ".css" or ".scss";
    }

    private static bool IsComponentLike(string rel)
    {
        var ext = Path.GetExtension(rel).ToLowerInvariant();
        return ext is ".tsx" or ".jsx" or ".vue" or ".svelte" or ".html";
    }

    private static bool IsEntrypoint(string absolute)
    {
        var name = Path.GetFileName(absolute).ToLowerInvariant();
        return name is "server.js" or "server.ts" or "app.js" or "app.ts"
            or "index.js" or "index.ts" or "main.py" or "app.py" or "main.go" or "program.cs";
    }

    private static bool MatchesAny(string value, params string[] options)
    {
        foreach (var o in options)
            if (string.Equals(value, o, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    private static bool ContainsSegment(string path, params string[] segments)
    {
        foreach (var s in segments)
            if (path.Contains($"/{s}/", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
