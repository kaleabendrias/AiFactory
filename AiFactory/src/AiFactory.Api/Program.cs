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
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<IntegrationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDbContext<ProjectsDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDbContext<EngineDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDbContext<QualityDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddDbContext<OrchestrationDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddIdentityInfrastructure();
builder.Services.AddAiInfrastructure(builder.Configuration);
builder.Services.AddIdentityModule();
builder.Services.AddProjectsModule();
builder.Services.AddEngineModule();
builder.Services.AddQualityModule();
builder.Services.AddOrchestrationModule();
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
builder.Services.Configure<ProjectsAiOptions>(opts =>
{
    opts.Model = builder.Configuration[$"{OllamaOptions.SectionName}:ProductManagerModel"] ?? "llama3.1:8b";
    opts.TimeoutSeconds = builder.Configuration.GetValue<int?>($"{OllamaOptions.SectionName}:TimeoutSeconds") ?? 180;
    opts.Temperature = builder.Configuration.GetValue<double?>($"{OllamaOptions.SectionName}:Temperature") ?? 0.2;
});
builder.Services.Configure<EngineAiOptions>(opts =>
{
    opts.Model = builder.Configuration[$"{OllamaOptions.SectionName}:CoderModel"] ?? "qwen2.5-coder:14b";
    opts.TimeoutSeconds = builder.Configuration.GetValue<int?>($"{OllamaOptions.SectionName}:TimeoutSeconds") ?? 180;
    opts.Temperature = builder.Configuration.GetValue<double?>($"{OllamaOptions.SectionName}:Temperature") ?? 0.2;
});

var authority = builder.Configuration["Authentication:Keycloak:Authority"];
var audience = builder.Configuration["Authentication:Keycloak:Audience"];

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidAudience = audience,
            AudienceValidator = (audiences, securityToken, validationParameters) =>
            {
                if (string.IsNullOrWhiteSpace(audience))
                {
                    return false;
                }

                if (audiences.Any(a => string.Equals(a, audience, StringComparison.Ordinal)))
                {
                    return true;
                }

                return false;
            },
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
                {
                    return Task.CompletedTask;
                }

                // Keycloak often emits realm roles under realm_access.roles.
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
                            {
                                identity.AddClaim(new Claim("roles", value));
                            }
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

var app = builder.Build();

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

app.Run();
