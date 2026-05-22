namespace AiFactory.Infra.Identity;

public interface IAccessTokenIssuer
{
    IssuedToken Issue(string username, IEnumerable<string> roles);
}

public sealed record IssuedToken(string AccessToken, DateTimeOffset ExpiresAtUtc);
