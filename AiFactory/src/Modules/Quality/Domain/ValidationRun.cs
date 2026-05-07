namespace AiFactory.Modules.Quality.Domain;

public sealed class ValidationRun
{
    public Guid Id { get; private set; }
    public Guid CoderTaskId { get; private set; }
    public string Status { get; private set; } = "Pending";
    public string Summary { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private ValidationRun() { }

    public static ValidationRun Create(Guid coderTaskId, string summary)
    {
        return new ValidationRun
        {
            Id = Guid.NewGuid(),
            CoderTaskId = coderTaskId,
            Status = "Pending",
            Summary = summary.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
    }

    public void MarkStatus(string status)
    {
        Status = status.Trim();
    }
}
