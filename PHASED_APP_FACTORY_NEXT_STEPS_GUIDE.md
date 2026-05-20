# Phased App Factory Guide (Idea -> PM -> Coder -> QA -> Next Phase)

This guide matches your new workflow idea:
1. Admin submits overall app idea (3 paragraphs).
2. PM creates phase plan (phase 1, phase 2, ...).
3. Coder implements and submits build result.
4. QA reviews/scoring.
5. If QA passes, PM can advance to next phase.
6. If QA fails, route back to Coder or PM and fix before continuing.

---

## 1. What is now implemented in code

New orchestration domain model exists in:
- `AiFactory/src/Modules/Orchestration/Domain/AppIdea.cs`
- `AiFactory/src/Modules/Orchestration/Domain/DeliveryPhase.cs`

Persistence exists in:
- `AiFactory/src/Modules/Orchestration/Persistence/OrchestrationDbContext.cs`

Phase lifecycle endpoints exist in:
- `AiFactory/src/Modules/Orchestration/OrchestrationModuleExtensions.cs`

Commands implemented:
- Create app idea
- Create phase
- Submit coder build
- Submit QA review
- Advance phase
- Query workflow

---

## 2. Phase State Model

Current phase states:
- `Planned`
- `Built`
- `NeedsCoderFix`
- `QaPassed`
- `NeedsFix` (with `NeedsFixBy = PM|Coder`)
- `Completed`

Decision rules:
- coder submit with `BuildPassed=false` -> `NeedsCoderFix`
- QA score >= 80 -> `QaPassed`
- QA score < 80 -> `NeedsFix` and routed:
  - `<50` => PM fix
  - `50..79` => Coder fix
- only `QaPassed` can be advanced to `Completed`

---

## 3. Endpoint Contract (Current)

Base: `/api/orchestration`

## 3.1 PM endpoints

- `POST /api/orchestration/apps` (`ProductManager`)
- `GET /api/orchestration/apps/{appId}` (`ProductManager`)
- `POST /api/orchestration/phases` (`ProductManager`)
- `POST /api/orchestration/phases/{phaseId}/advance` (`ProductManager`)

## 3.2 Coder endpoint

- `POST /api/orchestration/phases/{phaseId}/coder-submit` (`Coder`)

## 3.3 QA endpoint

- `POST /api/orchestration/phases/{phaseId}/qa-review` (`Reviewer`)

---

## 4. Request Payloads

## 4.1 Create app idea (3 paragraphs)

```json
{
  "name": "AI Ecommerce Platform",
  "generalIdea": "Paragraph 1...\n\nParagraph 2...\n\nParagraph 3..."
}
```

## 4.2 Create phase plan

```json
{
  "appIdeaId": "<app-guid>",
  "phaseNumber": 1,
  "title": "Phase 1 - Auth + Product Catalog",
  "pmPlan": "Detailed PM plan for phase 1 including scope, risks, acceptance criteria."
}
```

## 4.3 Coder submit

```json
{
  "buildSummary": "Implemented APIs, migrations, validation, and build passed.",
  "buildPassed": true
}
```

## 4.4 QA review

```json
{
  "score": 72,
  "findings": "Security checks pass, but pagination bug and one failing integration test."
}
```

## 4.5 Advance phase

No body required.

---

## 5. End-to-End cURL Flow

## 5.1 Create app idea

```bash
curl -i -X POST 'http://localhost:5276/api/orchestration/apps' \
  -H "Authorization: Bearer $PM_TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{
    "name":"AI Ecommerce Platform",
    "generalIdea":"Paragraph 1...\n\nParagraph 2...\n\nParagraph 3..."
  }'
```

## 5.2 Create phase 1

```bash
curl -i -X POST 'http://localhost:5276/api/orchestration/phases' \
  -H "Authorization: Bearer $PM_TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{
    "appIdeaId":"<app-guid>",
    "phaseNumber":1,
    "title":"Phase 1 - Auth + Catalog",
    "pmPlan":"Detailed PM plan"
  }'
```

## 5.3 Coder submit build

```bash
curl -i -X POST 'http://localhost:5276/api/orchestration/phases/<phase-guid>/coder-submit' \
  -H "Authorization: Bearer $CODER_TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"buildSummary":"Build passed and tests green","buildPassed":true}'
```

## 5.4 QA review

```bash
curl -i -X POST 'http://localhost:5276/api/orchestration/phases/<phase-guid>/qa-review' \
  -H "Authorization: Bearer $QA_TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"score":88,"findings":"All acceptance criteria passed"}'
```

## 5.5 PM advances to next phase

```bash
curl -i -X POST 'http://localhost:5276/api/orchestration/phases/<phase-guid>/advance' \
  -H "Authorization: Bearer $PM_TOKEN"
```

## 5.6 PM checks full workflow state

```bash
curl -i 'http://localhost:5276/api/orchestration/apps/<app-guid>' \
  -H "Authorization: Bearer $PM_TOKEN"
```

---

## 6. Database Migration Steps (Required)

You must create migrations for new/changed schemas:

## 6.1 Orchestration schema

```bash
cd AiFactory/src

dotnet ef migrations add InitOrchestrationWorkflow \
  --project Modules/Orchestration/AiFactory.Modules.Orchestration.csproj \
  --startup-project AiFactory.Api/AiFactory.Api.csproj \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project Modules/Orchestration/AiFactory.Modules.Orchestration.csproj \
  --startup-project AiFactory.Api/AiFactory.Api.csproj
```

## 6.2 Engine schema update (`WorkItemId`)

```bash
dotnet ef migrations add AddWorkItemIdToCoderTask \
  --project Modules/Engine/AiFactory.Modules.Engine.csproj \
  --startup-project AiFactory.Api/AiFactory.Api.csproj \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project Modules/Engine/AiFactory.Modules.Engine.csproj \
  --startup-project AiFactory.Api/AiFactory.Api.csproj
```

## 6.3 Quality schema update (`validation_runs`)

```bash
dotnet ef migrations add AddValidationRuns \
  --project Modules/Quality/AiFactory.Modules.Quality.csproj \
  --startup-project AiFactory.Api/AiFactory.Api.csproj \
  --output-dir Persistence/Migrations

dotnet ef database update \
  --project Modules/Quality/AiFactory.Modules.Quality.csproj \
  --startup-project AiFactory.Api/AiFactory.Api.csproj
```

---

## 7. How to connect this to PM/Coder Ollama next

Use this orchestration workflow as control-plane and trigger AI generation from capabilities:

- PM model call goes in `Projects` module (planning text/tickets)
- Coder model call goes in `Engine` module (artifact generation)
- QA model (optional later) goes in `Quality` module

Orchestration should only coordinate and enforce stage transitions, not generate content directly.

---

## 8. Best-practice hardening you should do next

1. Add phase prerequisite checks:
- disallow creating phase N+1 before phase N completed.

2. Add rework loop endpoint:
- PM/Coder marks fix done and returns phase to `Built` for QA rerun.

3. Add audit trail table:
- who changed phase state, old/new state, timestamp.

4. Add idempotency keys for orchestration POST endpoints.

5. Add integration tests for each phase transition rule.

---

## 9. Suggested next implementation file set

- `Modules/Orchestration/Application/Commands/MarkFixDone/*`
- `Modules/Orchestration/Application/Commands/EnqueueNextPhase/*`
- `Modules/Orchestration/Domain/PhaseTransitionLog.cs`
- `Modules/Orchestration/Application/Queries/ListPhaseTransitions/*`

---

This gives you the exact behavior you described: phased delivery with quality gate and regression routing before the next phase.

---

## 10. New Hardening + AI Endpoints Added

### 10.1 Idempotency
For orchestration POST calls, send optional header:

```bash
-H "Idempotency-Key: <uuid-or-stable-key>"
```

Supported operations:
- create app
- create phase
- coder submit
- QA review
- advance
- mark fix done
- enqueue next phase

### 10.2 Rework loop
If QA fails, use:

```bash
POST /api/orchestration/phases/{phaseId}/fix-done
```

Body:

```json
{
  "fixedBy": "Coder",
  "fixSummary": "Applied bug fixes and reran checks.",
  "idempotencyKey": "phase1-fix-1"
}
```

This returns phase to `Built` so QA can re-review.

### 10.3 Enqueue next phase safely

```bash
POST /api/orchestration/apps/{appId}/enqueue-next-phase
```

Body:

```json
{
  "title": "Phase 2 - Orders and Checkout",
  "pmPlan": "Detailed PM plan for phase 2",
  "idempotencyKey": "app1-phase2-enqueue"
}
```

This is blocked unless current phase is `Completed`.

### 10.4 Phase transition logs

```bash
GET /api/orchestration/phases/{phaseId}/transitions
```

Returns old/new status, changedBy, changedAt.

### 10.5 PM Ollama endpoint (Projects module)

```bash
POST /api/product-manager/work-items/ai/plan
```

Body:

```json
{
  "featureName": "Phase 1 Auth and Catalog",
  "context": "Need secure auth, role policies, and catalog listing APIs"
}
```

### 10.6 Coder Ollama generation endpoint (Engine module)

```bash
POST /api/coder/tasks/{id}/generate
```

This generates artifacts via coder model and writes them to external output root configured in:
- `AiAgents:CodeOutput:RootPath`

