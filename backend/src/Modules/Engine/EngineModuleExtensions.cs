using AiFactory.Modules.Engine.Application.Commands.CreateCoderTask;
using AiFactory.Modules.Engine.Application.Commands.DeleteCoderTask;
using AiFactory.Modules.Engine.Application.Commands.GenerateCoderArtifacts;
using AiFactory.Modules.Engine.Application.Commands.UpdateCoderTask;
using AiFactory.Modules.Engine.Application.Ai;
using AiFactory.Modules.Engine.Application.Queries.GetCoderTaskById;
using AiFactory.Modules.Engine.Application.Queries.ListCoderTasks;
using AiFactory.Modules.Engine.Facade;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AiFactory.Modules.Engine;

public static class EngineModuleExtensions
{
    public static IServiceCollection AddEngineModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(IModuleMarker).Assembly));
        services.AddValidatorsFromAssembly(typeof(IModuleMarker).Assembly, includeInternalTypes: true);
        services.AddScoped<ICodeGenerationFacade, CodeGenerationFacade>();
        services.AddScoped<ICodeGenerationAiService, CodeGenerationAiService>();

        return services;
    }

    public static IEndpointRouteBuilder MapEngineModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/coder/tasks")
            .WithTags("Coder")
            .RequireAuthorization("AdminOnly");

        group.MapPost("/", async (CreateCoderTaskBody body, ISender sender, CancellationToken ct) =>
        {
            var command = new CreateCoderTaskCommand(body.WorkItemId, body.Title, body.Description, body.AcceptanceCriteria);
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/coder/tasks/{result.Id}", result);
        });

        group.MapGet("/", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListCoderTasksQuery(), ct);
            return Results.Ok(result);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetCoderTaskByIdQuery(id), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateCoderTaskBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new UpdateCoderTaskCommand(
                id,
                body.Title,
                body.Description,
                body.AcceptanceCriteria,
                body.Status,
                body.OutputPath), ct);

            return Results.Ok(result);
        });

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            await sender.Send(new DeleteCoderTaskCommand(id), ct);
            return Results.NoContent();
        });

        group.MapPost("/{id:guid}/generate", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GenerateCoderArtifactsCommand(id), ct);
            return Results.Ok(result);
        });

        return endpoints;
    }

    public sealed record UpdateCoderTaskBody(
        string Title,
        string Description,
        string AcceptanceCriteria,
        string Status,
        string? OutputPath);

    public sealed record CreateCoderTaskBody(
        Guid WorkItemId,
        string Title,
        string Description,
        string AcceptanceCriteria);
}
