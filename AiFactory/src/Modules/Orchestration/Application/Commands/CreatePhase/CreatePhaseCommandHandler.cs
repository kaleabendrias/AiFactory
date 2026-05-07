using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;

public sealed class CreatePhaseCommandHandler(OrchestrationDbContext dbContext)
    : IRequestHandler<CreatePhaseCommand, DeliveryPhaseDto>
{
    public async Task<DeliveryPhaseDto> Handle(CreatePhaseCommand request, CancellationToken ct)
    {
        var appExists = await dbContext.AppIdeas.AnyAsync(x => x.Id == request.AppIdeaId, ct);
        if (!appExists)
            throw new KeyNotFoundException("App idea not found.");

        var entity = DeliveryPhase.Create(request.AppIdeaId, request.PhaseNumber, request.Title, request.PmPlan);
        dbContext.DeliveryPhases.Add(entity);
        await dbContext.SaveChangesAsync(ct);

        return new DeliveryPhaseDto(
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
    }
}
