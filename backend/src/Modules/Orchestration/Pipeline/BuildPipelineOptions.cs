namespace AiFactory.Modules.Orchestration.Pipeline;

public sealed class BuildPipelineOptions
{
    public const string SectionName = "BuildPipeline";

    public int PhaseCount { get; set; } = 5;
    public int StepPaceSeconds { get; set; } = 30;
    public bool AutoQa { get; set; } = true;
    public int AutoQaScore { get; set; } = 90;
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// Per-phase objective. The pipeline reads PhaseObjectives[phaseIndex - 1]
    /// and feeds it to the PM + Coder prompts so each phase has a focused intent
    /// (backend foundation → backend completion → frontend → polish).
    /// </summary>
    public List<string> PhaseObjectives { get; set; } = new()
    {
        "Backend foundation under `backend/`: project manifest, env-driven config, structured logging, " +
            "primary routes/controllers/services/repositories, database schema/migrations, " +
            "error handling middleware, smoke tests. EVERY backend file MUST live under `backend/`. " +
            "NO frontend in this phase.",

        "Backend completion (still under `backend/`): input validation, authn/authz, idempotency, " +
            "additional endpoints implementing every domain use-case, integration tests, OpenAPI " +
            "spec or equivalent. Still NO frontend.",

        "Frontend foundation under `frontend/`: appropriate stack (React+TS / Vue / Svelte / etc.), " +
            "routing, design tokens, layout shell, a typed API client module that points at the " +
            "backend, and global state plumbing. No business screens yet — just the scaffold. " +
            "EVERY frontend file MUST live under `frontend/`.",

        "Frontend features under `frontend/`: implement one screen/component per major user flow. " +
            "EVERY button, form submit, and link MUST be wired to a real backend endpoint via the " +
            "API client. EVERY interactive control must show a loading state while pending and a " +
            "disabled state during submit. Render error states from API failures. Match the backend " +
            "endpoints exactly.",

        "Polish + integration: empty states, skeleton loaders, accessibility (aria-*, focus rings, " +
            "keyboard nav), end-to-end smoke tests that exercise the UI against the backend. " +
            "Update the root README with `cd backend && …` and `cd frontend && …` commands."
    };
}
