using AiFactory.Modules.Projects.Application.Commands.CreateProductWorkItem;
using AiFactory.Modules.Projects.Application.Commands.UpdateProductWorkItemStatus;
using AiFactory.Modules.Projects.Application.Ai;
using AiFactory.Modules.Projects.Application.Queries.GetProductWorkItemById;
using AiFactory.Modules.Projects.Application.Queries.ListProductWorkItem;
using AiFactory.Modules.Projects.Facade;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AiFactory.Modules.Projects;

public static class ProjectsModuleExtensions
{
    public static IServiceCollection AddProjectsModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(IModuleMarker).Assembly));
        services.AddValidatorsFromAssembly(typeof(IModuleMarker).Assembly, includeInternalTypes: true);
        services.AddScoped<IPlanningFacade, PlanningFacade>();
        services.AddScoped<IProductManagerAiService, ProductManagerAiService>();

        return services;
    }

    public static IEndpointRouteBuilder MapProjectsModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/product-manager/work-items")
            .WithTags("Product Manager")
            .RequireAuthorization("ProductManager");

        group.MapPost("/", async (CreateProductWorkItemCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/product-manager/work-items/{result.Id}", result);
        });

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListProductWorkItemQuery(), ct);
            return Results.Ok(result);
        });

        group.MapPost("/ai/plan", async (PmPlanRequest body, IProductManagerAiService ai, CancellationToken ct) =>
        {
            var result = await ai.GeneratePlanAsync(body, ct);
            return Results.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetProductWorkItemByIdQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        group.MapPatch("/{id:guid}/status", async (Guid id, UpdateStatusBody body, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new UpdateProductWorkItemStatusCommand(id, body.NewStatus), ct);
            return Results.NoContent();
        });

        return endpoints;
    }

    public sealed record UpdateStatusBody(string NewStatus);
}
