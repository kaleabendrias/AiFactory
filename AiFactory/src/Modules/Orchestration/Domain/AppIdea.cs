namespace AiFactory.Modules.Orchestration.Domain;

public sealed class AppIdea
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string GeneralIdea { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private AppIdea() { }

    public static AppIdea Create(string name, string generalIdea)
    {
        return new AppIdea
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            GeneralIdea = generalIdea.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
    }
}
