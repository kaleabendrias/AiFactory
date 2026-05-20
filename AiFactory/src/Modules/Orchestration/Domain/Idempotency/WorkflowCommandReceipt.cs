namespace AiFactory.Modules.Orchestration.Domain.Idempotency;

public sealed class WorkflowCommandReceipt
{
    public Guid Id { get; private set; }
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string Operation { get; private set; } = string.Empty;
    public string ResponseJson { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private WorkflowCommandReceipt() { }

    public static WorkflowCommandReceipt Create(string key, string operation, string responseJson)
    {
        return new WorkflowCommandReceipt
        {
            Id = Guid.NewGuid(),
            IdempotencyKey = key,
            Operation = operation,
            ResponseJson = responseJson,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
