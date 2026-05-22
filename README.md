# AiFactory

An Admin-only platform that compresses months of engineering work into a single day with one click.

## Repository layout

```
backend/        .NET 9 modular monolith (PM + Coder + QA orchestration)
frontend/       React + TypeScript Admin Mission Control dashboard
docs/           RUNBOOK, UAT, DEMO
infrastructure/ docker-compose for Postgres, Keycloak, Ollama
scripts/        ai-trial.sh — end-to-end smoke test
```

## Quickstart

```bash
# 1. infra (Postgres, Keycloak, Ollama via docker-compose)
docker compose up -d

# 2. backend
dotnet run --project backend/src/AiFactory.Api -- --migrate
dotnet run --project backend/src/AiFactory.Api

# 3. frontend
cd frontend
npm install
npm run dev
```

Open <http://localhost:5173>.

## Single promise

**One role.** Admin.
**One CTA.** Build App.
**One pipeline.** PM → Coder → QA → advance, with live transitions.

See `docs/DEMO.md` for the full walkthrough.
