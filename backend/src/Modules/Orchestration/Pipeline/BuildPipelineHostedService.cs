using System.Text;
using AiFactory.Core.Storage;
using AiFactory.Modules.Engine.Application.Ai;
using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Projects.Application.Ai;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiFactory.Modules.Orchestration.Pipeline;

public sealed class BuildPipelineHostedService(
    IBuildJobQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<BuildPipelineOptions> options,
    ILogger<BuildPipelineHostedService> logger) : BackgroundService
{
    private readonly BuildPipelineOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation(
            "BuildPipeline started. PhaseCount={PhaseCount} StepPaceSeconds={Pace} AutoQa={AutoQa}",
            _options.PhaseCount, _options.StepPaceSeconds, _options.AutoQa);

        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await RunJobAsync(job, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "BuildPipeline job failed appId={AppId}", job.AppIdeaId);
            }
        }
    }

    private async Task RunJobAsync(BuildJobRequest job, CancellationToken ct)
    {
        var jobStarted = DateTimeOffset.UtcNow;
        logger.LogInformation("Starting build pipeline appId={AppId} triggeredBy={TriggeredBy} phaseCount={PhaseCount}",
            job.AppIdeaId, job.TriggeredBy, _options.PhaseCount);

        var phaseOutcomes = new List<PhaseOutcome>();

        for (var phaseIndex = 1; phaseIndex <= _options.PhaseCount; phaseIndex++)
        {
            var phaseId = phaseIndex == 1
                ? job.InitialPhaseId
                : await GetOrCreatePhaseAsync(job.AppIdeaId, phaseIndex, ct);

            if (phaseId == Guid.Empty)
            {
                logger.LogWarning("Pipeline aborting: could not resolve phase {Phase} for appId={AppId}", phaseIndex, job.AppIdeaId);
                break;
            }

            logger.LogInformation("Pipeline phase {Phase} starting appId={AppId} phaseId={PhaseId}",
                phaseIndex, job.AppIdeaId, phaseId);

            var outcome = await ExecutePhaseAsync(job.AppIdeaId, phaseId, phaseIndex, job.TriggeredBy, ct);
            phaseOutcomes.Add(outcome);

            if (!outcome.Succeeded)
            {
                logger.LogWarning(
                    "Pipeline halted at phase {Phase} appId={AppId} reason={Reason}",
                    phaseIndex, job.AppIdeaId, outcome.FailureReason ?? "unknown");
                break;
            }
        }

        await WriteBuildReportAsync(job.AppIdeaId, phaseOutcomes, jobStarted, ct);

        var any = phaseOutcomes.Any(o => o.Succeeded);
        logger.LogInformation(
            "Pipeline finished appId={AppId} totalPhases={Total} successfulPhases={Ok} durationSeconds={Duration}",
            job.AppIdeaId, phaseOutcomes.Count, phaseOutcomes.Count(o => o.Succeeded),
            (int)(DateTimeOffset.UtcNow - jobStarted).TotalSeconds);

        if (!any)
            logger.LogWarning("Pipeline produced no successful phases for appId={AppId}", job.AppIdeaId);
    }

    private async Task<PhaseOutcome> ExecutePhaseAsync(Guid appId, Guid phaseId, int phaseNumber, string actor, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<OrchestrationDbContext>();
        var pmAi = sp.GetRequiredService<IProductManagerAiService>();
        var coderAi = sp.GetRequiredService<ICodeGenerationAiService>();
        var artifactStore = sp.GetRequiredService<ICodeArtifactStore>();
        var outputRoot = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()["AiAgents:CodeOutput:RootPath"]
            ?? throw new InvalidOperationException("AiAgents:CodeOutput:RootPath not configured.");

        var phase = await db.DeliveryPhases.FirstOrDefaultAsync(x => x.Id == phaseId, ct);
        var app = await db.AppIdeas.FirstOrDefaultAsync(x => x.Id == appId, ct);
        if (phase is null || app is null)
        {
            return PhaseOutcome.Skipped(phaseNumber, "phase or app missing");
        }

        if (phase.Status == "Completed")
        {
            logger.LogInformation("Pipeline skipping already-Completed phase {Phase} id={PhaseId}", phaseNumber, phaseId);
            return PhaseOutcome.Success(phaseNumber, 0, null);
        }

        if (phase.Status is not ("Planned" or "NeedsCoderFix"))
        {
            return PhaseOutcome.Failed(phaseNumber,
                $"Pipeline cannot start phase from status '{phase.Status}'. Allowed: Planned, NeedsCoderFix.");
        }

        // Single-app-folder layout: every phase writes into the same dir.
        var appDir = BuildAppDirectoryName(app.Name, appId);
        var appAbsoluteRoot = Path.GetFullPath(Path.Combine(outputRoot, appDir));

        // Build a snapshot of what's already on disk so AI calls see continuity.
        var snapshot = CodebaseSnapshot.BuildOrEmpty(appAbsoluteRoot);

        // Per-phase objective from config (backend foundation → backend completion → frontend → polish).
        var objective = phaseNumber - 1 < _options.PhaseObjectives.Count
            ? _options.PhaseObjectives[phaseNumber - 1]
            : "Continue improving the codebase consistently with the existing stack.";

        var continuityHeader = (phaseNumber == 1
            ? "This is phase 1 — bootstrap the project from scratch."
            : $"This is phase {phaseNumber} — you are EXTENDING an existing codebase. " +
              "Do not redo existing files unless you must change them. Add new files in the right folders. " +
              "Match the style, dependencies, and folder structure already on disk.")
            + $"\n\nPHASE {phaseNumber} OBJECTIVE:\n{objective}";

        // Step 1: PM agent ----------------------------------------------------
        string pmPlanText = phase.PmPlan;
        string? pmError = null;
        try
        {
            var pmContext =
                app.GeneralIdea +
                $"\n\n{continuityHeader}\n\n" +
                $"Phase {phaseNumber}: {phase.Title}\n\n" +
                snapshot;

            var pmResp = await pmAi.GeneratePlanAsync(new PmPlanRequest(app.Name, pmContext), ct);
            pmPlanText = System.Text.Json.JsonSerializer.Serialize(pmResp, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

            var phaseForPlan = await db.DeliveryPhases.FirstAsync(x => x.Id == phaseId, ct);
            phaseForPlan.UpdatePmPlan(Truncate(pmPlanText, 11_500));
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Pipeline PM ok phaseId={PhaseId} bytes={Bytes}", phaseId, pmPlanText.Length);
        }
        catch (Exception ex)
        {
            pmError = ex.Message;
            logger.LogError(ex, "Pipeline PM failed phaseId={PhaseId} reason={Reason}", phaseId, ex.Message);
        }

        await PaceAsync(ct);

        // Step 2: Coder + persistence ----------------------------------------
        string buildSummary;
        bool buildPassed;
        string? rootPath = null;
        int filesWritten = 0;

        if (pmError is not null)
        {
            buildSummary = $"PM agent failed: {pmError}";
            buildPassed = false;
        }
        else
        {
            try
            {
                var coderBrief = $"{continuityHeader}\n\nPlan for this phase:\n{pmPlanText}\n\n{snapshot}";
                var coderResp = await coderAi.GenerateArtifactsAsync(coderBrief, ct);
                if (coderResp.Files is { Count: > 0 })
                {
                    // All phases land in the same folder (no /phase-N subdir).
                    var writeResult = await artifactStore.WriteArtifactsAsync(
                        new CodeArtifactWriteRequest(appDir, coderResp.Files),
                        ct);
                    buildSummary = $"Phase {phaseNumber}: wrote/updated {writeResult.WrittenFiles.Count} files in {writeResult.RootPath}.";
                    buildPassed = true;
                    rootPath = writeResult.RootPath;
                    filesWritten = writeResult.WrittenFiles.Count;
                    logger.LogInformation("Pipeline Coder ok phaseId={PhaseId} files={Files} root={Root}",
                        phaseId, writeResult.WrittenFiles.Count, writeResult.RootPath);
                }
                else
                {
                    buildSummary = "Coder produced no files.";
                    buildPassed = false;
                }
            }
            catch (Exception ex)
            {
                buildSummary = $"Coder failed: {ex.Message}";
                buildPassed = false;
                logger.LogError(ex, "Pipeline Coder failed phaseId={PhaseId} reason={Reason}", phaseId, ex.Message);
            }
        }

        var phaseForBuild = await db.DeliveryPhases.FirstAsync(x => x.Id == phaseId, ct);
        var oldStatus = phaseForBuild.Status;
        phaseForBuild.SubmitCoderBuild(Truncate(buildSummary, 3_900), buildPassed);
        await db.SaveChangesAsync(ct);
        await LogTransitionAsync(db, phaseId, oldStatus, phaseForBuild.Status, actor, ct);

        if (!buildPassed)
            return PhaseOutcome.Failed(phaseNumber, buildSummary);

        await PaceAsync(ct);

        // Step 3: QA inspects the WHOLE app folder, not only this phase's diff.
        if (_options.AutoQa && rootPath is not null)
        {
            var allFiles = CodebaseSnapshot.ListAllFiles(rootPath);
            var report = CodebaseStructureCheck.Inspect(allFiles, rootPath, phaseNumber);
            logger.LogInformation(
                "Pipeline QA structure check phaseId={PhaseId} score={Score} issues={Issues}",
                phaseId, report.Score, report.Issues.Count);

            var phaseForQa = await db.DeliveryPhases.FirstAsync(x => x.Id == phaseId, ct);
            var qaOld = phaseForQa.Status;
            phaseForQa.SubmitQaReview(report.Score, Truncate(report.Findings, 3_900));
            await db.SaveChangesAsync(ct);
            await LogTransitionAsync(db, phaseId, qaOld, phaseForQa.Status, actor, ct);

            await PaceAsync(ct);

            if (phaseForQa.Status == "QaPassed")
            {
                var phaseForAdvance = await db.DeliveryPhases.FirstAsync(x => x.Id == phaseId, ct);
                var advOld = phaseForAdvance.Status;
                phaseForAdvance.MarkReadyForNextPhase();
                await db.SaveChangesAsync(ct);
                await LogTransitionAsync(db, phaseId, advOld, phaseForAdvance.Status, actor, ct);
            }
            else
            {
                // Non-passing QA halts the pipeline so the Admin can read the findings.
                return PhaseOutcome.Failed(phaseNumber,
                    $"QA score {report.Score}/100. {report.Findings}");
            }
        }

        return PhaseOutcome.Success(phaseNumber, filesWritten, rootPath);
    }

    private async Task<Guid> GetOrCreatePhaseAsync(Guid appId, int phaseNumber, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrchestrationDbContext>();

        var existing = await db.DeliveryPhases
            .Where(x => x.AppIdeaId == appId && x.PhaseNumber == phaseNumber)
            .Select(x => x.Id)
            .FirstOrDefaultAsync(ct);
        if (existing != Guid.Empty)
        {
            logger.LogInformation("Pipeline reusing existing phase {Phase} id={PhaseId}", phaseNumber, existing);
            return existing;
        }

        var entity = DeliveryPhase.Create(
            appId,
            phaseNumber,
            $"Phase {phaseNumber}",
            $"Auto-generated plan for phase {phaseNumber}.");
        db.DeliveryPhases.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }

    private async Task WriteBuildReportAsync(Guid appId, List<PhaseOutcome> outcomes, DateTimeOffset jobStarted, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var sp = scope.ServiceProvider;
        var artifactStore = sp.GetRequiredService<ICodeArtifactStore>();
        var db = sp.GetRequiredService<OrchestrationDbContext>();

        var app = await db.AppIdeas.FirstOrDefaultAsync(x => x.Id == appId, ct);
        if (app is null) return;

        var sb = new StringBuilder();
        sb.AppendLine($"# Build report — {app.Name}");
        sb.AppendLine();
        sb.AppendLine($"- App id: `{appId}`");
        sb.AppendLine($"- Started: {jobStarted:o}");
        sb.AppendLine($"- Finished: {DateTimeOffset.UtcNow:o}");
        sb.AppendLine($"- Duration: {(int)(DateTimeOffset.UtcNow - jobStarted).TotalSeconds} seconds");
        sb.AppendLine($"- Phases attempted: {outcomes.Count}");
        sb.AppendLine($"- Phases succeeded: {outcomes.Count(o => o.Succeeded)}");
        sb.AppendLine($"- Total files generated: {outcomes.Sum(o => o.FilesWritten)}");
        sb.AppendLine();
        sb.AppendLine("## Per-phase outcomes");
        sb.AppendLine();
        foreach (var o in outcomes)
        {
            sb.AppendLine($"### Phase {o.PhaseNumber} — {(o.Succeeded ? "SUCCESS" : "FAILED")}");
            if (o.Succeeded)
            {
                sb.AppendLine($"- Files written: {o.FilesWritten}");
                if (!string.IsNullOrWhiteSpace(o.RootPath))
                    sb.AppendLine($"- Output: `{o.RootPath}`");
            }
            else
            {
                sb.AppendLine($"- Reason: {o.FailureReason}");
            }
            sb.AppendLine();
        }

        try
        {
            // Place the report at the app root so each app folder is self-contained.
            await artifactStore.WriteArtifactsAsync(
                new CodeArtifactWriteRequest(
                    BuildAppDirectoryName(app.Name, appId),
                    new[] { new GeneratedFile("BUILD_REPORT.md", sb.ToString()) }),
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Build report write failed appId={AppId}", appId);
        }
    }

    private static string BuildAppDirectoryName(string appName, Guid appId)
    {
        var slug = Slugify(appName);
        if (slug.Length == 0) slug = "app";
        if (slug.Length > 40) slug = slug[..40];
        return $"{slug}-{appId.ToString("n").Substring(0, 8)}";
    }

    private static string Slugify(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        var lastDash = false;
        foreach (var c in raw.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c)) { sb.Append(c); lastDash = false; }
            else if (!lastDash && sb.Length > 0) { sb.Append('-'); lastDash = true; }
        }
        return sb.ToString().Trim('-');
    }

    private async Task LogTransitionAsync(OrchestrationDbContext db, Guid phaseId, string oldStatus, string newStatus, string actor, CancellationToken ct)
    {
        if (string.Equals(oldStatus, newStatus, StringComparison.Ordinal)) return;
        db.PhaseTransitionLogs.Add(PhaseTransitionLog.Create(phaseId, oldStatus, newStatus, actor));
        await db.SaveChangesAsync(ct);
    }

    private async Task PaceAsync(CancellationToken ct)
    {
        if (_options.StepPaceSeconds > 0)
            await Task.Delay(TimeSpan.FromSeconds(_options.StepPaceSeconds), ct);
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];

    private sealed record PhaseOutcome(int PhaseNumber, bool Succeeded, int FilesWritten, string? RootPath, string? FailureReason)
    {
        public static PhaseOutcome Success(int phase, int files, string? root) => new(phase, true, files, root, null);
        public static PhaseOutcome Failed(int phase, string reason) => new(phase, false, 0, null, reason);
        public static PhaseOutcome Skipped(int phase, string reason) => new(phase, false, 0, null, reason);
    }
}
