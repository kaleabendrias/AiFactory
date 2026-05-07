using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;

public sealed class SubmitQaReviewCommandHandler(OrchestrationDbContext dbContext)
    : IRequestHandler<SubmitQaReviewCommand, DeliveryPhaseDto>
{
    public async Task<DeliveryPhaseDto> Handle(SubmitQaReviewCommand request, CancellationToken ct)
    {
        var entity = await dbContext.DeliveryPhases
            .FirstOrDefaultAsync(x => x.Id == request.PhaseId, ct)
            ?? throw new KeyNotFoundException("Phase not found.");

        entity.SubmitQaReview(request.Score, request.Findings);
        await dbContext.SaveChangesAsync(ct);

        return new DeliveryPhaseDto(entity.Id, entity.AppIdeaId, entity.PhaseNumber, entity.Title, entity.PmPlan,
            entity.Status, entity.CoderBuildSummary, entity.CoderBuildPassed, entity.QaScore, entity.QaFindings,
            entity.NeedsFixBy, entity.CreatedAtUtc, entity.UpdatedAtUtc);
    }
}
