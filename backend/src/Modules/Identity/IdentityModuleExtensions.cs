using AiFactory.Infra.Identity;
using AiFactory.Infra.Identity.Contracts;
using AiFactory.Modules.Identity.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiFactory.Modules.Identity;

public static class IdentityModuleExtensions
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(IModuleMarker).Assembly));

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/identity")
            .WithTags("Identity");

        group.MapPost("/login", (
            LoginRequest body,
            IAccessTokenIssuer issuer,
            IOptions<AuthOptions> auth,
            ILoggerFactory loggerFactory) =>
        {
            var logger = loggerFactory.CreateLogger("Identity.Login");
            var options = auth.Value;

            if (string.IsNullOrWhiteSpace(body.Username) || string.IsNullOrWhiteSpace(body.Password))
            {
                logger.LogWarning("Login rejected: empty credentials.");
                return Results.Json(new { error = "Username and password are required." }, statusCode: StatusCodes.Status400BadRequest);
            }

            var usernameMatches = string.Equals(body.Username, options.AdminUsername, StringComparison.Ordinal);
            var passwordMatches = ConstantTimeEquals(body.Password, options.AdminPassword);

            if (!usernameMatches || !passwordMatches)
            {
                logger.LogWarning("Login failed for username={Username}", body.Username);
                return Results.Json(new { error = "Invalid credentials." }, statusCode: StatusCodes.Status401Unauthorized);
            }

            var roles = new[] { "Admin" };
            var token = issuer.Issue(options.AdminUsername, roles);
            logger.LogInformation("Login success username={Username} expiresAtUtc={ExpiresAtUtc:o}", body.Username, token.ExpiresAtUtc);
            return Results.Ok(new LoginResponse(token.AccessToken, token.ExpiresAtUtc, options.AdminUsername, roles));
        });

        group.MapGet("/me", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetMyProfileQuery(), ct);
            return Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        return endpoints;
    }

    private static bool ConstantTimeEquals(string a, string b)
    {
        if (a.Length != b.Length) return false;
        var diff = 0;
        for (var i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }
}
