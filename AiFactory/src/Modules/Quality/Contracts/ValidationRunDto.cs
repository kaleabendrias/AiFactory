namespace AiFactory.Modules.Quality.Contracts;

public sealed record ValidationRunDto(
    Guid Id,
    Guid CoderTaskId,
    string Status,
    string Summary,
    DateTimeOffset CreatedAtUtc);
