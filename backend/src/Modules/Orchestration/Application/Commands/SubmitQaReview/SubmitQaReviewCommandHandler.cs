using AiFactory.Core.Security;
using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Orchestration.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;

public sealed class SubmitQaReviewCommandHandler(
    OrchestrationDbContext dbContext,
    IWorkflowIdempotencyService idempotencyService,
    IPhaseTransitionAuditService auditService,
    ICurrentUser currentUser)
    : IRequestHandler<SubmitQaReviewCommand, DeliveryPhaseDto>
{
    public async Task<DeliveryPhaseDto> Handle(SubmitQaReviewCommand request, CancellationToken ct)
    {
        var cached = await idempotencyService.TryGetAsync<DeliveryPhaseDto>(request.IdempotencyKey ?? string.Empty, "SubmitQaReview", ct);
        if (cached is not null)
            return cached;

        var entity = await dbContext.DeliveryPhases
            .FirstOrDefaultAsync(x => x.Id == request.PhaseId, ct)
            ?? throw new KeyNotFoundException("Phase not found.");

        var oldStatus = entity.Status;
        entity.SubmitQaReview(request.Score, request.Findings);
        await dbContext.SaveChangesAsync(ct);
        await auditService.LogAsync(entity.Id, oldStatus, entity.Status, currentUser.UserName ?? "unknown", ct);

        var response = new DeliveryPhaseDto(entity.Id, entity.AppIdeaId, entity.PhaseNumber, entity.Title, entity.PmPlan,
            entity.Status, entity.CoderBuildSummary, entity.CoderBuildPassed, entity.QaScore, entity.QaFindings,
            entity.NeedsFixBy, entity.CreatedAtUtc, entity.UpdatedAtUtc);
        await idempotencyService.SaveAsync(request.IdempotencyKey ?? string.Empty, "SubmitQaReview", response, ct);
        return response;
    }
}
