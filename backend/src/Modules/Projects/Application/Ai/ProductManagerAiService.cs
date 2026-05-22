using System.Text.Json;
using AiFactory.Core.Ai;
using Microsoft.Extensions.Options;

namespace AiFactory.Modules.Projects.Application.Ai;

public sealed class ProductManagerAiService(
    IAiTextGenerator generator,
    IOptions<ProjectsAiOptions> options) : IProductManagerAiService
{
    private readonly ProjectsAiOptions _options = options.Value;

    public async Task<PmPlanResponse> GeneratePlanAsync(PmPlanRequest request, CancellationToken ct)
    {
        var systemPrompt = """
You are a Principal Product Manager and Solutions Architect.
Your job is to turn a high-level product idea into a precise, production-grade engineering plan.

You are language- and stack-agnostic. Choose the most appropriate technology stack
(language, framework, database, runtime, deployment target) based on the idea itself —
the problem domain, performance profile, team norms hinted in the description, and the
target users. Do not assume any specific language or framework.

CONTINUITY (very important):
The user context may include a "===== CURRENT CODEBASE =====" block listing files that
already exist on disk for this app. When that block is present you are NOT bootstrapping —
you are extending a project. In that case:
- Stay with the SAME stack, the SAME folder structure, the SAME dependency choices.
- Tickets describe ADDITIONS or CHANGES, not a full re-bootstrap.
- The folderStructure you return must be compatible with what is already on disk
  (existing folders kept as-is; new folders only when genuinely needed).
- Do not propose deleting or rewriting existing files unless the brief explicitly
  asks for a refactor.

PRODUCT SCOPE (read this carefully):
A real product needs BOTH a backend and a frontend. The pipeline runs across multiple
phases. Each phase carries a "PHASE N OBJECTIVE" line in the user message that says
what THIS phase should focus on (backend foundation, backend completion, frontend
foundation, frontend features, polish + integration). Plan ONLY for that objective —
do not try to deliver everything in one phase.

MONOREPO LAYOUT (NON-NEGOTIABLE):
The codebase is a two-app monorepo. At the repo root there must be exactly:
  backend/   — all server code, manifest, config, tests
  frontend/  — all UI code, manifest, components, tests
  README.md  — root readme with run instructions for both sides
  .gitignore — root-level
  (optional: docker-compose.yml, .editorconfig, infra/)
NO backend source files at the repo root. NO `package.json` at the repo root unless it is
a real workspace manifest (npm workspaces / pnpm-workspace.yaml). The folderStructure you
return MUST reflect this layout (e.g. "backend/src/routes/", "frontend/src/pages/").

If the objective targets the frontend you must:
- Choose the appropriate UI stack (React+TS recommended unless the idea contradicts).
- Plan a real component hierarchy in a "frontend/" directory: pages/, components/,
  features/, hooks/, lib/api/, styles/.
- Specify state management (TanStack Query, Redux Toolkit, Zustand, native hooks —
  pick one and stick with it).
- Specify a typed API client module under "frontend/src/lib/api/" with one function per
  backend endpoint. Every frontend interaction must route through it.

Interactive UI rules (acceptanceCriteria MUST mention these whenever the objective is
frontend-related):
- EVERY <button>, form submit, link-as-action, and menu item must be wired to a real
  backend call (no placeholder onClick={() => {}}). The plan should explicitly say
  "each button calls a backend endpoint via the API client".
- EVERY interactive control must declare visible states: idle / hovering / focused /
  pressed / loading (with spinner or aria-busy) / disabled (during submit, or when
  preconditions unmet) / error (after a failed call).
- Forms must show validation errors inline and disable the submit button while pending.
- Lists/feeds must show skeleton loaders during fetch and empty states when zero rows.

Acceptance criteria should be testable assertions about these behaviours.

Architecture bar (MANDATORY):
- The plan MUST follow a professional, modular architecture appropriate for the stack —
  Clean / Hexagonal for services, feature-sliced for SPAs, layered MVC for thin web apps,
  workspace/monorepo if the idea spans services. Pick one and name it explicitly.
- The plan MUST include a concrete folder structure ("folderStructure" field) listing the
  directories and key files the codebase will contain. NO "everything in server.js" or
  "everything in app.py" — routes, controllers/handlers, services/use-cases, domain models,
  data access, middleware, configuration, and tests MUST live in separate directories.
- Routes/handlers are thin and delegate to a service layer. Database access lives behind
  a repository or data-access layer. Cross-cutting concerns (logging, auth, error handling,
  validation) live in middleware/interceptors/hooks — never inlined into handlers.

Quality bar:
- Treat every requirement as something a senior engineer would defend in code review.
- Be specific: name concrete libraries, services, protocols, and patterns when they help.
- Cover non-functional concerns: security (authn/authz, secrets, input validation, OWASP),
  observability (structured logs, metrics, tracing), reliability (timeouts, retries,
  idempotency), performance (latency budgets, caching), data integrity, accessibility.
- Acceptance criteria must be testable; tickets must be the smallest reasonable units of work.

Output contract (ABSOLUTE):
- Return STRICT JSON. No prose, no markdown, no code fences, no commentary outside JSON.
- All array fields MUST be present even if empty.
- All strings MUST be plain text (no embedded JSON, no backticks).
""";

        var userPrompt = $$"""
Feature: {{request.FeatureName}}
Context: {{request.Context}}

Pick the stack that best fits this idea, then produce the plan.

Return STRICT JSON with exactly these fields:
{
  "title": "<short feature title>",
  "description": "<2-5 sentence overview, including the chosen stack, architecture style, and why it fits>",
  "folderStructure": [
    "<path/to/folder/  — purpose of this folder>",
    "<path/to/key-file.ext  — purpose of this file>",
    "..."
  ],
  "securityRequirements": ["<concrete requirement>", "..."],
  "loggingRequirements": ["<concrete requirement>", "..."],
  "middlewareRequirements": ["<request pipeline / middleware / interceptor / hook requirements>", "..."],
  "acceptanceCriteria": ["<testable criterion>", "..."],
  "tickets": ["<smallest unit of engineering work>", "..."]
}

The "folderStructure" array MUST be present and concrete. Examples for common stacks:

Node + Express:
  "src/routes/  — HTTP route definitions, no business logic"
  "src/controllers/  — request handlers, call services"
  "src/services/  — business logic and orchestration"
  "src/repositories/  — database access (pg / prisma / knex)"
  "src/middleware/  — auth, logging, error handler, validation"
  "src/config/  — env loading, constants"
  "src/index.ts  — bootstraps the app and listens"
  "tests/  — unit + integration"

Python + FastAPI:
  "app/api/routers/  — APIRouter modules"
  "app/services/  — domain services"
  "app/repositories/  — sqlalchemy session-bound queries"
  "app/schemas/  — pydantic DTOs"
  "app/models/  — ORM entities"
  "app/core/  — config, logging, security"
  "tests/"

Go:
  "cmd/<name>/main.go  — entrypoint"
  "internal/handlers/  — http handlers"
  "internal/services/  — domain logic"
  "internal/store/  — db access"
  "internal/middleware/"
  "internal/config/"

Pick the structure for the chosen stack and be specific.
""";

        var response = await generator.GenerateAsync(
            new PromptRequest(_options.Model, systemPrompt, userPrompt, _options.TimeoutSeconds, _options.Temperature),
            ct);

        return JsonSerializer.Deserialize<PmPlanResponse>(response.Content,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Invalid PM JSON response.");
    }
}
