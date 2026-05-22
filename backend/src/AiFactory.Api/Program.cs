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
using System.Text;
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

builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddAiInfrastructure(builder.Configuration);
builder.Services.AddIdentityModule();
builder.Services.AddProjectsModule();
builder.Services.AddEngineModule();
builder.Services.AddQualityModule();
builder.Services.AddOrchestrationModule(builder.Configuration);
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

var authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>()
    ?? throw new InvalidOperationException("'Auth' configuration section is required.");

if (string.IsNullOrWhiteSpace(authOptions.SigningKey) || authOptions.SigningKey.Length < 32)
{
    throw new InvalidOperationException("Auth:SigningKey must be at least 32 characters.");
}

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authOptions.SigningKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = authOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = authOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "preferred_username",
            RoleClaimType = "roles"
        };
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = ctx =>
            {
                var logger = ctx.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>().CreateLogger("JwtAuth");
                logger.LogWarning(ctx.Exception, "JWT authentication failed: {Message}", ctx.Exception.Message);
                return Task.CompletedTask;
            },
            OnChallenge = ctx =>
            {
                var logger = ctx.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>().CreateLogger("JwtAuth");
                logger.LogInformation("JWT challenge: error={Error} description={Description}", ctx.Error, ctx.ErrorDescription);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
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

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins("http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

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

app.UseCors();
app.UseMiddleware<GlobalExceptionMiddleware>();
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

public partial class Program;
