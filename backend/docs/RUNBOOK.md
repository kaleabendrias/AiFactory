# AiFactory Operations Runbook

Operational guide for running, monitoring, and recovering the AiFactory API.

## 1. Service topology

| Component | Purpose | Endpoint (dev default) |
|-----------|---------|------------------------|
| AiFactory.Api | HTTP API host (modular monolith) | `https://localhost:7044` |
| PostgreSQL | Persistence for all six schemas (`orchestration`, `engine`, `quality`, `projects`, `identity`, `integration`) | `Host=localhost;Port=5432` |
| Ollama | Local LLM runtime (PM + Coder models) | `http://localhost:11434` |
| Keycloak | OIDC provider for JWT issuance | `http://localhost:8080/realms/aifactory` |

## 2. Startup order

1. Start PostgreSQL.
2. Start Keycloak and confirm the `aifactory` realm is reachable: `curl http://localhost:8080/realms/aifactory/.well-known/openid-configuration`.
3. Start Ollama and pull required models:
   ```bash
   ollama pull llama3.1:8b
   ollama pull qwen2.5-coder:14b
   ollama pull llava
   ```
4. Apply database migrations (one-off):
   ```bash
   dotnet run --project src/AiFactory.Api -- --migrate
   ```
5. Start the API:
   ```bash
   dotnet run --project src/AiFactory.Api
   ```

## 3. Configuration surface

Required configuration keys (resolved via `appsettings.*.json`, environment variables, or user-secrets):

| Key | Required | Validation |
|-----|----------|------------|
| `ConnectionStrings:DefaultConnection` | yes | non-empty; checked at startup |
| `Authentication:Keycloak:Authority` | yes | must be absolute URL |
| `Authentication:Keycloak:Audience` | yes | non-empty |
| `AiAgents:Ollama:BaseUrl` | yes | absolute URL |
| `AiAgents:Ollama:TimeoutSeconds` | yes | 5–600 |
| `AiAgents:Ollama:ProductManagerModel` | yes | non-empty |
| `AiAgents:Ollama:CoderModel` | yes | non-empty |
| `AiAgents:CodeOutput:RootPath` | yes | non-empty |
| `AiAgents:CodeOutput:AllowedExtensions` | yes | at least one entry, each starts with `.` |
| `Database:ApplyMigrationsOnStartup` | optional | bool; `true` runs migrations on boot |

All option classes use `ValidateOnStart` — a misconfigured environment fails fast at startup with a descriptive error.

**Secrets must not live in `appsettings.json`.** Use environment variables (`ConnectionStrings__DefaultConnection`, `Authentication__Keycloak__Audience`) or `dotnet user-secrets` for local development.

## 4. Health endpoints

| Endpoint | Meaning | Use case |
|----------|---------|----------|
| `GET /health` | Process is up. Returns 200 with no dependency checks. | Liveness probe (k8s `livenessProbe`). |
| `GET /ready` | All `ready`-tagged checks pass (six DbContexts + Ollama). | Readiness probe / load-balancer gate. |

A 503 from `/ready` indicates: the DB is unreachable, migrations are missing, or Ollama is not responding to `/api/tags`.

## 5. Common failure modes

| Symptom | Likely cause | First check |
|---------|--------------|-------------|
| Startup fails with `OptionsValidationException` | A required option is missing or malformed | Read the exception message — it names each violated rule |
| 503 from `/ready`, healthy `/health` | DB or Ollama dependency down | `kubectl logs` or `journalctl`, then curl the dependency directly |
| 401 on every endpoint | Keycloak unreachable, wrong audience, or clock skew | Verify `.well-known/openid-configuration` returns; check JWT `aud` matches config |
| 409 on retry of `Idempotency-Key` | None — replay is intentional and returns cached response | No action |
| `InvalidOperationException: Ollama generation failed after 3 attempts` | Model not pulled, or Ollama is OOM | `ollama list`, `ollama ps`; restart Ollama; consider smaller model |
| `Phase cannot advance unless QA passed.` | Caller invoked `/advance` before `/qa-review` with score ≥ 80 | Inspect phase status via `GET /api/orchestration/apps/{appId}` |

## 6. Database operations

- **Apply pending migrations**: `dotnet run --project src/AiFactory.Api -- --migrate`
- **Add a new migration** (per DbContext, see `src/Modules/*/Persistence/Migrations/`):
  ```bash
  dotnet ef migrations add <Name> \
    --project src/Modules/Orchestration/AiFactory.Modules.Orchestration.csproj \
    --startup-project src/AiFactory.Api/AiFactory.Api.csproj \
    --context OrchestrationDbContext \
    --output-dir Persistence/Migrations
  ```
- **Schema layout**: each module owns a dedicated PostgreSQL schema (`orchestration`, `engine`, `quality`, `projects`, `identity`, `integration`). Cross-module FKs are forbidden — use integration events.

## 7. Observability

- Ollama calls are logged with `requestId`, `model`, `attempt`, and `latencyMs`. Filter by `requestId` to follow a single generation across retries.
- Phase transitions are persisted to `orchestration.phase_transition_logs` with the actor (`ChangedBy`) and timestamp — this is the source of truth for workflow audit.
- Idempotency receipts live in `orchestration.workflow_command_receipts` keyed by `(IdempotencyKey, Operation)`.

## 8. Incident playbook

1. **Acknowledge**: capture the symptom, the failing endpoint, and the trace/request id.
2. **Triage**: hit `/ready` to localise the broken dependency.
3. **Stabilise**: if Ollama is the cause, fail open by disabling AI endpoints at the gateway — the workflow command endpoints continue working.
4. **Recover**: restart the failing dependency, then re-run the AI trial script (`scripts/ai-trial.sh`) to confirm the loop is healthy.
5. **Postmortem**: link affected commits and update this runbook with any new failure mode.
