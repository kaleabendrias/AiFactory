using System.Text.Json;
using AiFactory.Modules.Orchestration.Domain.Idempotency;
using AiFactory.Modules.Orchestration.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Services;

public sealed class WorkflowIdempotencyService(OrchestrationDbContext dbContext) : IWorkflowIdempotencyService
{
    public async Task<T?> TryGetAsync<T>(string idempotencyKey, string operation, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return default;

        var record = await dbContext.WorkflowCommandReceipts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.IdempotencyKey == idempotencyKey && x.Operation == operation, ct);

        if (record is null)
            return default;

        return JsonSerializer.Deserialize<T>(record.ResponseJson);
    }

    public async Task SaveAsync<T>(string idempotencyKey, string operation, T response, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return;

        var exists = await dbContext.WorkflowCommandReceipts
            .AnyAsync(x => x.IdempotencyKey == idempotencyKey && x.Operation == operation, ct);

        if (exists)
            return;

        var json = JsonSerializer.Serialize(response);
        dbContext.WorkflowCommandReceipts.Add(WorkflowCommandReceipt.Create(idempotencyKey, operation, json));
        await dbContext.SaveChangesAsync(ct);
    }
}
