# Refactor Changes Explained (Latest Pass)

This file explains the last refactor changes and the reasoning behind them.

## 1. Why this refactor was done

You asked to move from stage-based coupling (PM -> Coder -> QA as implicit stages) toward modular monolith best practices.

Main goals:
- modules represent capabilities
- cross-module communication is explicit
- workflow is coordinated by orchestration, not hidden coupling
- host remains composition root only

---

## 2. Capability-Based Model Introduced

Capabilities now represented in code:
- Planning: `Modules/Projects`
- CodeGeneration: `Modules/Engine`
- Validation: `Modules/Quality`
- Workflow Coordination: `Modules/Orchestration`

Identity remains cross-cutting auth/use-case module.

---

## 3. Explicit Versioned Contracts Added

Added in `AiFactory.Core/Contracts/V1`:
- `WorkPlanV1`
- `CodingTaskV1`
- `ValidationReportV1`

Why:
- remove implicit temporal coupling
- make inter-module data contracts intentional and versionable

---

## 4. Module Facade Layer Added

Added façade interfaces/implementations:
- Projects: `IPlanningFacade`, `PlanningFacade`
- Engine: `ICodeGenerationFacade`, `CodeGenerationFacade`
- Quality: `IValidationFacade`, `ValidationFacade`

Why:
- other modules consume capability APIs, not internal handlers/entities
- supports replaceability and cleaner boundaries

---

## 5. New Orchestration Module Added

New module:
- `Modules/Orchestration`

Core use-case implemented:
- `StartDeliveryWorkflowCommand`
- handler coordinates:
  1. create plan via planning facade
  2. create coding task via code-generation facade
  3. start validation via validation facade

Why:
- pipeline logic belongs in orchestration capability
- stage flow no longer leaks into individual modules

---

## 6. Validation Capability Materialized

Quality module now owns validation runs:
- Domain: `ValidationRun`
- Contract: `ValidationRunDto`
- Commands/Queries for create/list
- Endpoints via `QualityModuleExtensions`
- Persistence mapping in `quality.validation_runs`

Why:
- clear ownership of QA/validation report data

---

## 7. Coder Task Domain Refined

Engine CoderTask now includes:
- `WorkItemId`

Updated:
- entity
- DTO
- handlers
- validators
- endpoint request body
- db mapping

Why:
- explicit linkage between planning artifact and coding task

---

## 8. Composition Root Updated

`AiFactory.Api/Program.cs` now wires:
- Identity
- Projects
- Engine
- Quality
- Orchestration

Also maps all module endpoints and adds `Reviewer` policy.

Why:
- root composes, modules own behavior

---

## 9. Marker Cleanup Improvement

Each module now has:
- `IModuleMarker`
- `IIdentityMarker : IModuleMarker` (temporary compatibility)

Why:
- normalize module registration and reduce confusing naming over time

---

## 10. What was not changed (intentionally)

- Kafka was not expanded for internal module communication.
- AI runtime wiring was not embedded into host/module logic in this pass.

Reason:
- keep internal coordination in-process
- reserve Kafka for external eventual consistency boundaries

---

## 11. Current status

Module builds verified as successful in this environment:
- Projects
- Engine
- Quality

Environment still shows intermittent silent restore/build issue on some projects/solution runs, but core module refactor changes are in place.

---

## 12. Next actions for you

1. Run migrations for Engine (`WorkItemId`) and Quality (`validation_runs`).
2. Wire Ollama using the updated `OLLAMA_PRODUCT_MANAGER_AND_CODER_WIRING_GUIDE.md`.
3. Add architecture tests to prevent future boundary regressions.

