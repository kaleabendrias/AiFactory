namespace AiFactory.Infra.Identity.Contracts;

public sealed record MyProfileDto
(

    string? Subject,
    string? Username,
    IReadOnlyCollection<string> Roles
);