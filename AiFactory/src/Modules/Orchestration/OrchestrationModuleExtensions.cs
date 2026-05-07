using AiFactory.Modules.Orchestration.Application.Commands.AdvancePhase;
using AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;
using AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;
using AiFactory.Modules.Orchestration.Application.Commands.SubmitCoderBuild;
using AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;
using AiFactory.Modules.Orchestration.Application.Queries.GetAppWorkflow;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AiFactory.Modules.Orchestration;

public static class OrchestrationModuleExtensions
{
    public static IServiceCollection AddOrchestrationModule(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(IModuleMarker).Assembly));
        services.AddValidatorsFromAssembly(typeof(IModuleMarker).Assembly, includeInternalTypes: true);
        return services;
    }

    public static IEndpointRouteBuilder MapOrchestrationModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orchestration")
            .WithTags("Orchestration");

        group.MapPost("/apps", async (CreateAppIdeaCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/orchestration/apps/{result.Id}", result);
        }).RequireAuthorization("ProductManager");

        group.MapGet("/apps/{appId:guid}", async (Guid appId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetAppWorkflowQuery(appId), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).RequireAuthorization("ProductManager");

        group.MapPost("/phases", async (CreatePhaseCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/orchestration/phases/{result.Id}", result);
        }).RequireAuthorization("ProductManager");

        group.MapPost("/phases/{phaseId:guid}/coder-submit", async (Guid phaseId, SubmitCoderBuildBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SubmitCoderBuildCommand(phaseId, body.BuildSummary, body.BuildPassed), ct);
            return Results.Ok(result);
        }).RequireAuthorization("Coder");

        group.MapPost("/phases/{phaseId:guid}/qa-review", async (Guid phaseId, SubmitQaReviewBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SubmitQaReviewCommand(phaseId, body.Score, body.Findings), ct);
            return Results.Ok(result);
        }).RequireAuthorization("Reviewer");

        group.MapPost("/phases/{phaseId:guid}/advance", async (Guid phaseId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AdvancePhaseCommand(phaseId), ct);
            return Results.Ok(result);
        }).RequireAuthorization("ProductManager");

        return endpoints;
    }

    public sealed record SubmitCoderBuildBody(string BuildSummary, bool BuildPassed);
    public sealed record SubmitQaReviewBody(int Score, string Findings);
}
