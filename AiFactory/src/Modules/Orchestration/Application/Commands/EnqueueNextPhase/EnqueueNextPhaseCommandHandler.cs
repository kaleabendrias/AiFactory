using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Orchestration.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Commands.EnqueueNextPhase;

public sealed class EnqueueNextPhaseCommandHandler(
    OrchestrationDbContext dbContext,
    IWorkflowIdempotencyService idempotencyService)
    : IRequestHandler<EnqueueNextPhaseCommand, DeliveryPhaseDto>
{
    public async Task<DeliveryPhaseDto> Handle(EnqueueNextPhaseCommand request, CancellationToken ct)
    {
        var cached = await idempotencyService.TryGetAsync<DeliveryPhaseDto>(request.IdempotencyKey ?? string.Empty, "EnqueueNextPhase", ct);
        if (cached is not null)
            return cached;

        var appExists = await dbContext.AppIdeas.AnyAsync(x => x.Id == request.AppIdeaId, ct);
        if (!appExists)
            throw new KeyNotFoundException("App idea not found.");

        var lastPhase = await dbContext.DeliveryPhases
            .Where(x => x.AppIdeaId == request.AppIdeaId)
            .OrderByDescending(x => x.PhaseNumber)
            .FirstOrDefaultAsync(ct);

        var nextPhaseNumber = (lastPhase?.PhaseNumber ?? 0) + 1;

        if (lastPhase is not null && lastPhase.Status != "Completed")
            throw new InvalidOperationException("Cannot enqueue next phase until current phase is completed.");

        var entity = DeliveryPhase.Create(request.AppIdeaId, nextPhaseNumber, request.Title, request.PmPlan);
        dbContext.DeliveryPhases.Add(entity);
        await dbContext.SaveChangesAsync(ct);

        var response = new DeliveryPhaseDto(
            entity.Id,
            entity.AppIdeaId,
            entity.PhaseNumber,
            entity.Title,
            entity.PmPlan,
            entity.Status,
            entity.CoderBuildSummary,
            entity.CoderBuildPassed,
            entity.QaScore,
            entity.QaFindings,
            entity.NeedsFixBy,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);

        await idempotencyService.SaveAsync(request.IdempotencyKey ?? string.Empty, "EnqueueNextPhase", response, ct);
        return response;
    }
}
