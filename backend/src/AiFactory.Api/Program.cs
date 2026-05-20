using AiFactory.Api.Middleware;
using AiFactory.Api.Pipeline;
using AiFactory.Infra.Ai;
using AiFactory.Infra.Ai.Options;
using AiFactory.Infra.Data.Persistence;
using AiFactory.Infra.Identity;
using AiFactory.Modules.Engine;
using AiFactory.Modules.Engine.Application.Ai;
using AiFactory.Modules.Engine.Persistence;
using AiFactory.Modules.Identity;
using AiFactory.Modules.Identity.Persistence;
using AiFactory.Modules.Orchestration;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Projects;
using AiFactory.Modules.Projects.Application.Ai;
using AiFactory.Modules.Projects.Persistence;
using AiFactory.Modules.Quality;
using AiFactory.Modules.Quality.Persistence;
using System.Security.Claims;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<IntegrationDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddDbContext<ProjectsDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddDbContext<EngineDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddDbContext<QualityDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddDbContext<IdentityDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddDbContext<OrchestrationDbContext>(o => o.UseNpgsql(connectionString));

builder.Services.AddIdentityInfrastructure();
builder.Services.AddAiInfrastructure(builder.Configuration);
builder.Services.AddIdentityModule();
builder.Services.AddProjectsModule();
builder.Services.AddEngineModule();
builder.Services.AddQualityModule();
builder.Services.AddOrchestrationModule();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

builder.Services.AddOptions<ProjectsAiOptions>()
    .Configure<IConfiguration>((opts, cfg) =>
    {
        opts.Model = cfg[$"{OllamaOptions.SectionName}:ProductManagerModel"] ?? "llama3.1:8b";
        opts.TimeoutSeconds = cfg.GetValue<int?>($"{OllamaOptions.SectionName}:TimeoutSeconds") ?? 180;
        opts.Temperature = cfg.GetValue<double?>($"{OllamaOptions.SectionName}:Temperature") ?? 0.2;
    });

builder.Services.AddOptions<EngineAiOptions>()
    .Configure<IConfiguration>((opts, cfg) =>
    {
        opts.Model = cfg[$"{OllamaOptions.SectionName}:CoderModel"] ?? "qwen2.5-coder:14b";
        opts.TimeoutSeconds = cfg.GetValue<int?>($"{OllamaOptions.SectionName}:TimeoutSeconds") ?? 180;
        opts.Temperature = cfg.GetValue<double?>($"{OllamaOptions.SectionName}:Temperature") ?? 0.2;
    });

builder.Services.AddOptions<KeycloakOptions>()
    .Bind(builder.Configuration.GetSection(KeycloakOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var kc = builder.Configuration.GetSection(KeycloakOptions.SectionName).Get<KeycloakOptions>()
            ?? new KeycloakOptions();
        options.Authority = kc.Authority;
        options.Audience = kc.Audience;
        options.RequireHttpsMetadata = kc.RequireHttpsMetadata;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidAudience = kc.Audience,
            AudienceValidator = (audiences, _, _) =>
                !string.IsNullOrWhiteSpace(kc.Audience) &&
                audiences.Any(a => string.Equals(a, kc.Audience, StringComparison.Ordinal)),
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            NameClaimType = "preferred_username",
            RoleClaimType = "roles"
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.Identity is not ClaimsIdentity identity)
                    return Task.CompletedTask;

                var realmAccess = context.Principal.FindFirst("realm_access")?.Value;
                if (!string.IsNullOrWhiteSpace(realmAccess))
                {
                    using var doc = JsonDocument.Parse(realmAccess);
                    if (doc.RootElement.TryGetProperty("roles", out var roles) &&
                        roles.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var role in roles.EnumerateArray())
                        {
                            var value = role.GetString();
                            if (!string.IsNullOrWhiteSpace(value))
                                identity.AddClaim(new Claim("roles", value));
                        }
                    }
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("ProductManager", policy => policy.RequireRole("Admin", "Operator"));
    options.AddPolicy("Coder", policy => policy.RequireRole("Admin", "Operator"));
    options.AddPolicy("Reviewer", policy => policy.RequireRole("Admin", "Reviewer"));
});

builder.Services
    .AddHealthChecks()
    .AddDbContextCheck<OrchestrationDbContext>("db-orchestration", tags: ["ready", "db"])
    .AddDbContextCheck<EngineDbContext>("db-engine", tags: ["ready", "db"])
    .AddDbContextCheck<QualityDbContext>("db-quality", tags: ["ready", "db"])
    .AddDbContextCheck<ProjectsDbContext>("db-projects", tags: ["ready", "db"])
    .AddDbContextCheck<IdentityDbContext>("db-identity", tags: ["ready", "db"])
    .AddDbContextCheck<IntegrationDbContext>("db-integration", tags: ["ready", "db"])
    .AddCheck<OllamaHealthCheck>("ollama", tags: ["ready", "ai"]);

builder.Services.AddHttpClient<OllamaHealthCheck>((sp, client) =>
{
    var opts = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
    client.BaseAddress = new Uri(opts.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
});

var app = builder.Build();

if (args.Contains("--migrate"))
{
    await RunMigrationsAsync(app);
    return;
}

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await RunMigrationsAsync(app);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapIdentityModuleEndpoints();
app.MapProjectsModuleEndpoints();
app.MapEngineModuleEndpoints();
app.MapQualityModuleEndpoints();
app.MapOrchestrationModuleEndpoints();

app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();

static async Task RunMigrationsAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    await sp.GetRequiredService<IntegrationDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<ProjectsDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<EngineDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<QualityDbContext>().Database.MigrateAsync();
    await sp.GetRequiredService<OrchestrationDbContext>().Database.MigrateAsync();
}

public sealed class OllamaHealthCheck(HttpClient httpClient) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await httpClient.GetAsync("/api/tags", cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"Ollama reachable at {httpClient.BaseAddress}.")
                : HealthCheckResult.Degraded($"Ollama returned {(int)response.StatusCode}.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Ollama unreachable.", ex);
        }
    }
}
