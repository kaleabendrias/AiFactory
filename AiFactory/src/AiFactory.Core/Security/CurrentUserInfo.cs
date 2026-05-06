namespace AiFactory.Core.Security;

public sealed record CurrentUserInfo (
    bool IsAuthenticated,
    string? Subject,
    string? UserName,
    IReadOnlyCollection<string> Roles);