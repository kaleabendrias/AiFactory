using System.Security.Claims;
using AiFactory.Core.Security;
using Microsoft.AspNetCore.Http;

namespace AiFactory.Infra.Identity;

public sealed class HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public string? Subject => Principal?.FindFirstValue("sub");

    public string? UserName =>
        Principal?.FindFirstValue("preferred_username")
        ?? Principal?.Identity?.Name;

    public IReadOnlyCollection<string> Roles =>
        Principal?.Claims
            .Where(c => c.Type == ClaimTypes.Role || c.Type == "roles")
            .Select(c => c.Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray()
        ?? Array.Empty<string>();

    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;
}
