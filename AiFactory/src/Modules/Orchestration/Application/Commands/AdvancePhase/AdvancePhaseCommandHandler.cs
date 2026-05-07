using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Commands.AdvancePhase;

public sealed class AdvancePhaseCommandHandler(OrchestrationDbContext dbContext)
    : IRequestHandler<AdvancePhaseCommand, DeliveryPhaseDto>
{
    public async Task<DeliveryPhaseDto> Handle(AdvancePhaseCommand request, CancellationToken ct)
    {
        var entity = await dbContext.DeliveryPhases
            .FirstOrDefaultAsync(x => x.Id == request.PhaseId, ct)
            ?? throw new KeyNotFoundException("Phase not found.");

        entity.MarkReadyForNextPhase();
        await dbContext.SaveChangesAsync(ct);

        return new DeliveryPhaseDto(entity.Id, entity.AppIdeaId, entity.PhaseNumber, entity.Title, entity.PmPlan,
            entity.Status, entity.CoderBuildSummary, entity.CoderBuildPassed, entity.QaScore, entity.QaFindings,
            entity.NeedsFixBy, entity.CreatedAtUtc, entity.UpdatedAtUtc);
    }
}
