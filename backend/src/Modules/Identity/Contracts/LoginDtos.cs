namespace AiFactory.Infra.Identity.Contracts;

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, string Username, IReadOnlyCollection<string> Roles);
