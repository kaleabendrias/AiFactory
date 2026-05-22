using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;

namespace AiFactory.Modules.Orchestration.Tests;

public sealed class AuthEndpointTests : IClassFixture<AuthApiFactory>
{
    private readonly AuthApiFactory _factory;

    public AuthEndpointTests(AuthApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_With_Valid_Credentials_Returns_Token()
    {
        using var client = _factory.CreateClient();

        var resp = await client.PostAsJsonAsync("/api/identity/login", new { username = "admin", password = "admin" });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var body = await resp.Content.ReadFromJsonAsync<LoginBody>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.Contains("Admin", body.Roles);
    }

    [Fact]
    public async Task Login_With_Bad_Password_Returns_401()
    {
        using var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/identity/login", new { username = "admin", password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Protected_Endpoint_Without_Token_Returns_401()
    {
        using var client = _factory.CreateClient();
        var resp = await client.GetAsync($"/api/orchestration/apps/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Protected_Endpoint_With_Wrong_Role_Returns_403()
    {
        using var client = _factory.CreateClient();
        var token = AuthApiFactory.IssueTestToken(roles: new[] { "Viewer" });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync($"/api/orchestration/apps/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Protected_Endpoint_With_Admin_Token_Is_Authorized()
    {
        using var client = _factory.CreateClient();
        var token = AuthApiFactory.IssueTestToken(roles: new[] { "Admin" });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync($"/api/orchestration/apps/{Guid.NewGuid()}");

        // Authorized: must NOT be 401/403. NotFound is acceptable because the random Guid does not exist.
        Assert.NotEqual(HttpStatusCode.Unauthorized, resp.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Me_Endpoint_With_Admin_Token_Returns_Profile()
    {
        using var client = _factory.CreateClient();
        var token = AuthApiFactory.IssueTestToken(roles: new[] { "Admin" }, username: "admin");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resp = await client.GetAsync("/api/identity/me");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    private sealed record LoginBody(string AccessToken, DateTimeOffset ExpiresAtUtc, string Username, string[] Roles);
}

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "aifactory";
    public const string Audience = "aifactory-api";
    public const string SigningKey = "test-signing-key-must-be-32-chars-long-or-more";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureHostConfiguration(cfg =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5432;Database=aifactory_test;Username=aifactory;Password=aifactory",
                ["Auth:Issuer"] = Issuer,
                ["Auth:Audience"] = Audience,
                ["Auth:SigningKey"] = SigningKey,
                ["Auth:TokenLifetimeSeconds"] = "3600",
                ["Auth:AdminUsername"] = "admin",
                ["Auth:AdminPassword"] = "admin",
                ["AiAgents:Ollama:BaseUrl"] = "http://localhost:11434",
                ["AiAgents:Ollama:TimeoutSeconds"] = "180",
                ["AiAgents:Ollama:ProductManagerModel"] = "llama3.1:8b",
                ["AiAgents:Ollama:CoderModel"] = "qwen2.5-coder:14b",
                ["AiAgents:Ollama:Temperature"] = "0.2",
                ["AiAgents:CodeOutput:RootPath"] = "/tmp/aifactory-tests",
                ["AiAgents:CodeOutput:AllowOverwrite"] = "true",
                ["AiAgents:CodeOutput:MaxFilesPerGeneration"] = "10",
                ["AiAgents:CodeOutput:MaxFileSizeBytes"] = "524288",
                ["AiAgents:CodeOutput:AllowedExtensions:0"] = ".cs"
            });
        });
        return base.CreateHost(builder);
    }

    public static string IssueTestToken(string[] roles, string username = "admin")
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, username),
            new("preferred_username", username)
        };
        foreach (var r in roles)
        {
            claims.Add(new Claim("roles", r));
            claims.Add(new Claim(ClaimTypes.Role, r));
        }
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
