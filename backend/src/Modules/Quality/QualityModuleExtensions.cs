using AiFactory.Modules.Quality.Application.Commands.CreateValidationRun;
using AiFactory.Modules.Quality.Application.Queries.ListValidationRuns;
using AiFactory.Modules.Quality.Facade;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AiFactory.Modules.Quality;

public static class QualityModuleExtensions
{
    public static IServiceCollection AddQualityModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(IModuleMarker).Assembly));
        services.AddScoped<IValidationFacade, ValidationFacade>();
        return services;
    }

    public static IEndpointRouteBuilder MapQualityModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/validation/runs")
            .WithTags("Validation")
            .RequireAuthorization("AdminOnly");

        group.MapPost("/", async (CreateValidationRunCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/validation/runs/{result.Id}", result);
        });

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListValidationRunsQuery(), ct);
            return Results.Ok(result);
        });

        return endpoints;
    }
}
