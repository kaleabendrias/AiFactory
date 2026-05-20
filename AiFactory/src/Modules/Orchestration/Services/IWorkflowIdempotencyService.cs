namespace AiFactory.Modules.Orchestration.Services;

public interface IWorkflowIdempotencyService
{
    Task<T?> TryGetAsync<T>(string idempotencyKey, string operation, CancellationToken ct);
    Task SaveAsync<T>(string idempotencyKey, string operation, T response, CancellationToken ct);
}
