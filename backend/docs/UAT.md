# AiFactory User Acceptance Test Checklist

Each item must be exercised on a clean environment before release sign-off. Tester records pass/fail, evidence, and any deviation.

## Pre-flight

- [ ] PostgreSQL is reachable and contains the six AiFactory schemas.
- [ ] Keycloak `aifactory` realm exists with users assigned roles `Admin`, `Operator`, `Reviewer`.
- [ ] Ollama has `llama3.1:8b`, `qwen2.5-coder:14b`, and `llava` available.
- [ ] `dotnet run --project src/AiFactory.Api -- --migrate` exits 0 against a fresh database.
- [ ] API starts cleanly; `/ready` returns 200 with all six DB checks and `ollama` healthy.

## Persona 1 — Product Manager (Operator role)

- [ ] Can create an app idea (`POST /api/orchestration/apps`) and receives a 201 with the generated `Id`.
- [ ] Cannot create an app idea without `Operator` or `Admin` role (403 from Reviewer-only token).
- [ ] Can create phase 1 (`POST /api/orchestration/phases`).
- [ ] Cannot create phase 2 until phase 1 is `Completed` — receives a 400/409 with a clear reason.
- [ ] Replaying `POST /api/orchestration/apps` with the same `Idempotency-Key` returns the original response.
- [ ] Can advance a phase only after QA score ≥ 80 — early advance returns 400/409.
- [ ] Can enqueue the next phase after the current one is `Completed`.

## Persona 2 — Coder (Operator role)

- [ ] Can submit a coder build (`POST /api/orchestration/phases/{id}/coder-submit`) with `BuildPassed=true` and observe status flip to `Built`.
- [ ] Failed build (`BuildPassed=false`) sets `NeedsCoderFix` and `NeedsFixBy=Coder`.
- [ ] Cannot submit a build without `Coder` policy roles (403 with Reviewer-only token).
- [ ] Coder fix flow (`fix-done`) restores the phase to `Built` and clears `NeedsFixBy`.

## Persona 3 — QA Reviewer (Reviewer role)

- [ ] Can submit a QA review with score ≥ 80 → status `QaPassed`.
- [ ] Score 50–79 → status `NeedsFix`, `NeedsFixBy=Coder`.
- [ ] Score < 50 → status `NeedsFix`, `NeedsFixBy=PM`.
- [ ] Cannot submit a QA review with an `Operator`-only token (403).
- [ ] Can list phase transitions and see each status hop with the acting user and UTC timestamp.

## Cross-cutting

- [ ] All persisted artifacts live under the configured `AiAgents:CodeOutput:RootPath`; nothing escapes via `..`.
- [ ] Artifact upload of an unlisted extension is rejected.
- [ ] Artifact upload exceeding `MaxFileSizeBytes` is rejected.
- [ ] AI calls log `requestId`, `model`, `attempt`, and `latencyMs` for both PM and Coder flows.
- [ ] `OptionsValidationException` is raised at startup if a required config key is removed.

## Release sign-off

| Role | Name | Date | Signature |
|------|------|------|-----------|
| Engineering lead |  |  |  |
| QA lead |  |  |  |
| Product owner |  |  |  |
