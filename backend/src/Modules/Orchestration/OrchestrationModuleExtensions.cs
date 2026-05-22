using AiFactory.Modules.Orchestration.Application.Commands.AdvancePhase;
using AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;
using AiFactory.Modules.Orchestration.Application.Commands.EnqueueNextPhase;
using AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;
using AiFactory.Modules.Orchestration.Application.Commands.MarkFixDone;
using AiFactory.Modules.Orchestration.Application.Commands.SubmitCoderBuild;
using AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;
using AiFactory.Modules.Orchestration.Application.Queries.GetAppWorkflow;
using AiFactory.Modules.Orchestration.Application.Queries.ListPhaseTransitions;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Orchestration.Pipeline;
using AiFactory.Modules.Orchestration.Services;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AiFactory.Modules.Orchestration;

public static class OrchestrationModuleExtensions
{
    public static IServiceCollection AddOrchestrationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(IModuleMarker).Assembly));
        services.AddValidatorsFromAssembly(typeof(IModuleMarker).Assembly, includeInternalTypes: true);
        services.AddScoped<IWorkflowIdempotencyService, WorkflowIdempotencyService>();
        services.AddScoped<IPhaseTransitionAuditService, PhaseTransitionAuditService>();

        services.AddOptions<BuildPipelineOptions>()
            .Bind(configuration.GetSection(BuildPipelineOptions.SectionName));
        services.AddSingleton<IBuildJobQueue, InMemoryBuildJobQueue>();
        services.AddHostedService<BuildPipelineHostedService>();
        return services;
    }

    public static IEndpointRouteBuilder MapOrchestrationModuleEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orchestration")
            .WithTags("Orchestration");

        group.MapPost("/apps", async (CreateAppIdeaBody body, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            var command = new CreateAppIdeaCommand(body.Name, body.GeneralIdea, GetIdempotencyKey(http));
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/orchestration/apps/{result.Id}", result);
        }).RequireAuthorization("AdminOnly");

        group.MapGet("/apps/{appId:guid}", async (Guid appId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetAppWorkflowQuery(appId), ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/phases", async (CreatePhaseBody body, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            var command = new CreatePhaseCommand(body.AppIdeaId, body.PhaseNumber, body.Title, body.PmPlan, GetIdempotencyKey(http));
            var result = await sender.Send(command, ct);
            return Results.Created($"/api/orchestration/phases/{result.Id}", result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/phases/{phaseId:guid}/coder-submit", async (Guid phaseId, SubmitCoderBuildBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SubmitCoderBuildCommand(phaseId, body.BuildSummary, body.BuildPassed, body.IdempotencyKey), ct);
            return Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/phases/{phaseId:guid}/qa-review", async (Guid phaseId, SubmitQaReviewBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new SubmitQaReviewCommand(phaseId, body.Score, body.Findings, body.IdempotencyKey), ct);
            return Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/phases/{phaseId:guid}/advance", async (Guid phaseId, HttpContext http, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new AdvancePhaseCommand(phaseId, GetIdempotencyKey(http)), ct);
            return Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/phases/{phaseId:guid}/fix-done", async (Guid phaseId, MarkFixDoneBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new MarkFixDoneCommand(phaseId, body.FixedBy, body.FixSummary, body.IdempotencyKey), ct);
            return Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/apps/{appId:guid}/enqueue-next-phase", async (Guid appId, EnqueueNextPhaseBody body, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new EnqueueNextPhaseCommand(appId, body.Title, body.PmPlan, body.IdempotencyKey), ct);
            return Results.Created($"/api/orchestration/phases/{result.Id}", result);
        }).RequireAuthorization("AdminOnly");

        group.MapGet("/phases/{phaseId:guid}/transitions", async (Guid phaseId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ListPhaseTransitionsQuery(phaseId), ct);
            return Results.Ok(result);
        }).RequireAuthorization("AdminOnly");

        group.MapPost("/apps/{appId:guid}/run-pipeline", async (
            Guid appId,
            HttpContext http,
            OrchestrationDbContext db,
            IBuildJobQueue queue,
            CancellationToken ct) =>
        {
            var app = await db.AppIdeas.FirstOrDefaultAsync(x => x.Id == appId, ct);
            if (app is null) return Results.NotFound();

            var initialPhase = await db.DeliveryPhases
                .Where(x => x.AppIdeaId == appId)
                .OrderBy(x => x.PhaseNumber)
                .FirstOrDefaultAsync(ct);

            if (initialPhase is null)
                return Results.BadRequest(new { error = "Create phase 1 before starting the pipeline." });

            var actor = http.User?.Identity?.Name ?? "admin";
            await queue.EnqueueAsync(new BuildJobRequest(appId, initialPhase.Id, actor), ct);

            return Results.Accepted($"/api/orchestration/apps/{appId}", new { enqueued = true, appId, initialPhaseId = initialPhase.Id });
        }).RequireAuthorization("AdminOnly");

        return endpoints;
    }

    private static string? GetIdempotencyKey(HttpContext http)
        => http.Request.Headers.TryGetValue("Idempotency-Key", out var value) ? value.ToString() : null;

    public sealed record CreateAppIdeaBody(string Name, string GeneralIdea);
    public sealed record CreatePhaseBody(Guid AppIdeaId, int PhaseNumber, string Title, string PmPlan);
    public sealed record SubmitCoderBuildBody(string BuildSummary, bool BuildPassed, string? IdempotencyKey);
    public sealed record SubmitQaReviewBody(int Score, string Findings, string? IdempotencyKey);
    public sealed record MarkFixDoneBody(string FixedBy, string FixSummary, string? IdempotencyKey);
    public sealed record EnqueueNextPhaseBody(string Title, string PmPlan, string? IdempotencyKey);
}
