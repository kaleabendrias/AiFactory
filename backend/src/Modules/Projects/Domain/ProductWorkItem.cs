namespace AiFactory.Modules.Projects.Domain;

public sealed class ProductWorkItem
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    public static ProductWorkItem Create(string title, string description, string createdBy)
    {
        return new ProductWorkItem
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description.Trim(),
            Status = "Draft",
            CreatedBy = createdBy,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void MoveTo (string nextStatus)
    {
        Status = nextStatus;
    }
}