namespace AiFactory.Core.Security;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    string? Subject { get; }
    string? UserName { get; }
    IReadOnlyCollection<string> Roles { get; }
}