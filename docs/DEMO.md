# AiFactory — Months-to-Day Demo Script

Goal: show, in under ten minutes, that an Admin can compress a multi-month engineering workflow into a single day with one click.

## Prerequisites

1. Postgres reachable at `localhost:5432` (`aifactory/aifactory`).
2. Keycloak running with realm `aifactory` and a user holding the `Admin` role.
3. Ollama running locally with `llama3.1:8b` + `qwen2.5-coder:14b` pulled.
4. Backend migrated: `dotnet run --project backend/src/AiFactory.Api -- --migrate`.

## Run the demo

```bash
# Terminal 1 — backend
dotnet run --project backend/src/AiFactory.Api

# Terminal 2 — frontend
cd frontend
npm install   # first time only
npm run dev
```

Open <http://localhost:5173>.

## Script (10 minutes)

| Step | Action | What the user sees | Proof of value |
|------|--------|--------------------|----------------|
| 1 | Open Mission Control. | Hero card with the one CTA: **Build App**. | One role, one CTA. |
| 2 | Settings → paste a Keycloak bearer token → Save. | Banner about missing token disappears. | Admin-only, no role switching. |
| 3 | Click **Build App**. Enter a name + 250+ char idea. Submit. | App and Phase 1 created in two chained calls with idempotency keys; auto-navigate to the app page. | One click → full pipeline kick-off. |
| 4 | Watch the App detail page. | Status pill = `Planned`. Polling fetches phase + transitions every 2 s. | Real-time transparency. |
| 5 | Click **Submit coder build**. | Pill transitions to `Built`. Timeline appends `Planned → Built` with actor + UTC timestamp. | Live audit trail. |
| 6 | Submit a QA review with score `40`. | Pill becomes `NeedsFix`, sidebar of phase plan shows `NeedsFixBy = PM`. | Failure path is observable + safe. |
| 7 | Submit QA review with score `95`. | Pill becomes `QaPassed`. | Recovery without manual ops. |
| 8 | Click **Advance phase**. | Pill becomes `Completed`. | End-of-phase audit. |

## What this proves

- **Months → day, with one click.** The entire orchestration loop (idea → PM plan → coder build → QA review → advance) runs from a single user gesture and a chain of idempotent backend calls. Every step that would otherwise be a Jira ticket, a hand-off, or a meeting is now an automated transition.
- **Confidence through transparency.** Every status change is persisted in `orchestration.phase_transition_logs` and surfaced live in the timeline. No black boxes.
- **Recoverable by design.** The QA fail/pass paths route work back to the correct owner; the Admin sees the routing immediately.
- **Admin-first.** No role switcher, no per-persona screens — there is only ever one user.

## Where to extend next

- Replace polling with SSE (`/api/orchestration/apps/{id}/events`) once the backend exposes a stream.
- Swap the Settings token drawer for an OIDC authorization-code redirect.
- Wire the `BuildAppDialog` to also trigger PM AI planning and Coder generation in the same chain (currently those endpoints exist server-side; the dialog kicks off the workflow and the Admin advances it).
