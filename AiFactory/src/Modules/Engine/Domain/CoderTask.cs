namespace AiFactory.Modules.Engine.Domain;

public sealed class CoderTask
{
    public Guid Id { get; private set; }
    public Guid WorkItemId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string AcceptanceCriteria { get; private set; } = string.Empty;
    public string Status { get; private set; } = "Draft";
    public string? OutputPath { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private CoderTask() { }

    public static CoderTask Create(Guid workItemId, string title, string description, string acceptanceCriteria, string createdBy)
    {
        var now = DateTimeOffset.UtcNow;
        return new CoderTask
        {
            Id = Guid.NewGuid(),
            WorkItemId = workItemId,
            Title = title.Trim(),
            Description = description.Trim(),
            AcceptanceCriteria = acceptanceCriteria.Trim(),
            Status = "Draft",
            CreatedBy = createdBy,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void Update(string title, string description, string acceptanceCriteria, string status, string? outputPath)
    {
        Title = title.Trim();
        Description = description.Trim();
        AcceptanceCriteria = acceptanceCriteria.Trim();
        Status = status.Trim();
        OutputPath = string.IsNullOrWhiteSpace(outputPath) ? null : outputPath.Trim();
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
