# Ollama Wiring Guide (Current Refactored Codebase)

This guide matches the current capability-based modular monolith structure in your codebase.

## 1. Current Module Architecture

Current modules and ownership:
- `Modules/Projects`: Planning capability (Product Manager work items/plans)
- `Modules/Engine`: CodeGeneration capability (Coder tasks)
- `Modules/Quality`: Validation capability (validation runs/reports)
- `Modules/Orchestration`: Workflow coordination across Planning -> CodeGeneration -> Validation
- `Modules/Identity`: auth profile/use-case endpoints
- `AiFactory.Api`: composition root only

Key design rule:
- AI behavior belongs in capability modules.
- Host only wires dependencies and maps module endpoints.

---

## 2. Where Ollama should be wired

## 2.1 Product Manager model

Use in `Projects` module for plan/ticket generation.
Suggested interface location:
- `AiFactory/src/Modules/Projects/Application/Ai/IProductManagerAiService.cs`

## 2.2 Coder model

Use in `Engine` module for code artifact generation.
Suggested interface location:
- `AiFactory/src/Modules/Engine/Application/Ai/ICodeGenerationAiService.cs`

## 2.3 Shared technical adapters

Use shared infra adapter for Ollama HTTP and external artifact store.
Recommended new project:
- `AiFactory/src/AiFactory.Infra.Ai`

---

## 3. Required Configuration

Update `AiFactory/src/AiFactory.Api/appsettings.Development.json`:

```json
{
  "AiAgents": {
    "Ollama": {
      "BaseUrl": "http://localhost:11434",
      "TimeoutSeconds": 180,
      "ProductManagerModel": "llama3.1:8b",
      "CoderModel": "qwen2.5-coder:14b",
      "Temperature": 0.2
    },
    "CodeOutput": {
      "RootPath": "/mnt/aifactory-generated-code",
      "AllowOverwrite": false,
      "MaxFilesPerGeneration": 100,
      "MaxFileSizeBytes": 524288,
      "AllowedExtensions": [".cs", ".json", ".md", ".http", ".sql", ".yml"]
    }
  }
}
```

Important:
- Generated code output must stay outside this repository.

---

## 4. Core Abstractions to Add

Create in `AiFactory/src/AiFactory.Core`:

- `Ai/IAiTextGenerator.cs`
- `Ai/PromptRequest.cs`
- `Ai/PromptResult.cs`
- `Storage/ICodeArtifactStore.cs`
- `Storage/CodeArtifactWriteRequest.cs`
- `Storage/CodeArtifactWriteResult.cs`

Example:

```csharp
namespace AiFactory.Core.Ai;

public interface IAiTextGenerator
{
    Task<PromptResult> GenerateAsync(PromptRequest request, CancellationToken ct);
}

public sealed record PromptRequest(string Model, string SystemPrompt, string UserPrompt, int TimeoutSeconds, double Temperature);
public sealed record PromptResult(string Content, string? Raw);
```

```csharp
namespace AiFactory.Core.Storage;

public interface ICodeArtifactStore
{
    Task<CodeArtifactWriteResult> WriteArtifactsAsync(CodeArtifactWriteRequest request, CancellationToken ct);
}

public sealed record GeneratedFile(string RelativePath, string Content);
public sealed record CodeArtifactWriteRequest(string TaskId, IReadOnlyCollection<GeneratedFile> Files);
public sealed record CodeArtifactWriteResult(string RootPath, IReadOnlyCollection<string> WrittenFiles);
```

---

## 5. Infra AI Adapter Implementation

Create `AiFactory.Infra.Ai` with:
- `Options/OllamaOptions.cs`
- `Options/CodeOutputOptions.cs`
- `Ollama/OllamaTextGenerator.cs`
- `Storage/FileSystemCodeArtifactStore.cs`
- `DependencyInjection.cs`

`OllamaTextGenerator` should call:
- `POST /api/generate` on Ollama

`FileSystemCodeArtifactStore` must enforce:
- path traversal protection
- extension allowlist
- max files and max file size
- writes only under configured root

---

## 6. Product Manager Wiring (Projects module)

## 6.1 Add PM AI service

Create in `Modules/Projects/Application/Ai`:
- `IProductManagerAiService.cs`
- `ProductManagerAiService.cs`
- PM request/response contracts

Use model:
- `AiAgents:Ollama:ProductManagerModel`

## 6.2 Endpoint integration

In `ProjectsModuleExtensions.cs` add endpoint under ProductManager policy:

```csharp
group.MapPost("/ai/plan", async (PmPlanRequest body, IProductManagerAiService ai, CancellationToken ct) =>
{
    var result = await ai.GeneratePlanAsync(body, ct);
    return Results.Ok(result);
});
```

## 6.3 Prompt requirements for PM model

PM system prompt must force output of:
- security requirements
- logging requirements
- middleware requirements
- acceptance criteria
- implementation tickets
- strict JSON only

---

## 7. Coder Wiring (Engine module)

## 7.1 Add Coder AI service

Create in `Modules/Engine/Application/Ai`:
- `ICodeGenerationAiService.cs`
- `CodeGenerationAiService.cs`

Use model:
- `AiAgents:Ollama:CoderModel`

## 7.2 Add generation command

Create in `Modules/Engine/Application/Commands/GenerateCoderArtifacts`:
- command + handler

Handler flow:
1. Load coder task from `engine.coder_tasks`
2. Build coder prompt from task
3. Call coder model
4. Parse JSON `files[]`
5. Write files through `ICodeArtifactStore` to external root
6. Update task status + `OutputPath`

## 7.3 Add generation endpoint

In `EngineModuleExtensions.cs`:

```csharp
group.MapPost("/{id:guid}/generate", async (Guid id, ISender sender, CancellationToken ct) =>
{
    var result = await sender.Send(new GenerateCoderArtifactsCommand(id), ct);
    return Results.Ok(result);
});
```

---

## 8. Orchestration Module Integration (Important)

Current Orchestration module already coordinates Planning -> CodeGeneration -> Validation via facades.

Best practice with Ollama:
- Keep AI calls inside Projects/Engine capabilities.
- Orchestration should call capability facades only.
- Orchestration should not build PM/Coder prompts directly.

This preserves module boundaries and keeps orchestration policy-focused.

---

## 9. Program.cs Composition Wiring

In `AiFactory/src/AiFactory.Api/Program.cs` (composition root):

```csharp
builder.Services.AddAiInfrastructure(builder.Configuration);

builder.Services.AddIdentityModule();
builder.Services.AddProjectsModule();
builder.Services.AddEngineModule();
builder.Services.AddQualityModule();
builder.Services.AddOrchestrationModule();
```

No AI domain logic should be added into `Program.cs`.

---

## 10. Security + Engineering Constraints in Prompts

Both PM and Coder prompts must require:
- authentication and authorization checks
- validation rules
- compatibility with global exception middleware
- structured logging and correlation ids
- least privilege principles
- no plaintext secrets in output

Coder prompt must also enforce:
- strict machine-readable JSON output only
- no absolute paths
- no `..` traversal
- no writing into repository path assumptions

---

## 11. Storage Policy for Generated Code

Generated artifacts must be written to:
- `AiAgents:CodeOutput:RootPath`

Never to:
- `AiFactory/src/...`

Recommended output structure:
- `<RootPath>/<yyyyMMdd>/<coderTaskId>/...`

Persist in DB:
- task `OutputPath`
- optional manifest/checksum rows (recommended next)

---

## 12. cURL Verification Sequence

Get token:

```bash
TOKEN=$(curl -s -X POST 'http://localhost:8080/realms/aifactory/protocol/openid-connect/token' \
  -H 'Content-Type: application/x-www-form-urlencoded' \
  --data-urlencode 'grant_type=password' \
  --data-urlencode 'username=kaleab' \
  --data-urlencode 'password=kaleab123' \
  --data-urlencode 'client_id=aifactory-api' \
  --data-urlencode 'client_secret=Hm5tgXjk2eBsO2HBpf0PcqNuXfo7pZYK' | jq -r '.access_token')
```

Create work item:

```bash
curl -i -X POST 'http://localhost:5276/api/product-manager/work-items/' \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"title":"Add bulk import","description":"Secure import + audit logs"}'
```

Create coder task:

```bash
curl -i -X POST 'http://localhost:5276/api/coder/tasks/' \
  -H "Authorization: Bearer $TOKEN" \
  -H 'Content-Type: application/json' \
  -d '{"workItemId":"<work-item-guid>","title":"Implement import","description":"API+service","acceptanceCriteria":"authz+validation+tests"}'
```

Generate artifacts (after wiring):

```bash
curl -i -X POST 'http://localhost:5276/api/coder/tasks/<task-guid>/generate' \
  -H "Authorization: Bearer $TOKEN"
```

---

## 13. Recommended Next Hardening

1. Add architecture tests for forbidden cross-module references.
2. Add artifact manifest table with checksums.
3. Add outbox only for external notifications/events.
4. Add prompt/version audit trail per generation run.

This guide now aligns with your current refactored modular monolith and wires PM and Coder to separate Ollama models while preserving boundaries.
