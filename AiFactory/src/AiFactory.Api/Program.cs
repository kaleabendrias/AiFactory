using AiFactory.Infra.Data.Persistence;
using AiFactory.Infra.Identity;
using AiFactory.Modules.Engine.Persistence;
using AiFactory.Modules.Identity.Persistence;
using AiFactory.Modules.Projects.Persistence;
using AiFactory.Modules.Quality.Persistence;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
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

builder.Services.AddIdentityInfrastructure();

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

                // Standard case: aud contains expected audience.
                if (audiences.Any(a => string.Equals(a, audience, StringComparison.Ordinal)))
                {
                    return true;
                }

                // Keycloak common case: aud=account, azp=<client-id>.
                if (securityToken is System.IdentityModel.Tokens.Jwt.JwtSecurityToken jwt &&
                    jwt.Payload.TryGetValue("azp", out var azpObj) &&
                    string.Equals(azpObj?.ToString(), audience, StringComparison.Ordinal))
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


builder.Services.AddMediatR( cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(AiFactory.Modules.Identity.IIdentityMarker).Assembly);
    cfg.RegisterServicesFromAssembly(typeof(AiFactory.Modules.Projects.IIdentityMarker).Assembly);
});


builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("ProductManager", policy => policy.RequireRole("Admin", "Operator"));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
