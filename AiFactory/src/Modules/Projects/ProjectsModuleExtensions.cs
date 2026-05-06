using AiFactory.Modules.Projects.Application.Commands.CreateProductWorkItem;
using AiFactory.Modules.Projects.Application.Queries.ListProductWorkItem;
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
            cfg.RegisterServicesFromAssembly(typeof(IIdentityMarker).Assembly));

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

        return endpoints;
    }
}
