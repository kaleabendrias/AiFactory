using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Orchestration.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;

public sealed class CreatePhaseCommandHandler(
    OrchestrationDbContext dbContext,
    IWorkflowIdempotencyService idempotencyService)
    : IRequestHandler<CreatePhaseCommand, DeliveryPhaseDto>
{
    public async Task<DeliveryPhaseDto> Handle(CreatePhaseCommand request, CancellationToken ct)
    {
        var cached = await idempotencyService.TryGetAsync<DeliveryPhaseDto>(request.IdempotencyKey ?? string.Empty, "CreatePhase", ct);
        if (cached is not null)
            return cached;

        var appExists = await dbContext.AppIdeas.AnyAsync(x => x.Id == request.AppIdeaId, ct);
        if (!appExists)
            throw new KeyNotFoundException("App idea not found.");

        if (request.PhaseNumber > 1)
        {
            var previousCompleted = await dbContext.DeliveryPhases.AnyAsync(
                x => x.AppIdeaId == request.AppIdeaId &&
                     x.PhaseNumber == request.PhaseNumber - 1 &&
                     x.Status == "Completed",
                ct);

            if (!previousCompleted)
                throw new InvalidOperationException("Cannot create next phase until previous phase is completed.");
        }

        var entity = DeliveryPhase.Create(request.AppIdeaId, request.PhaseNumber, request.Title, request.PmPlan);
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
        await idempotencyService.SaveAsync(request.IdempotencyKey ?? string.Empty, "CreatePhase", response, ct);
        return response;
    }
}
