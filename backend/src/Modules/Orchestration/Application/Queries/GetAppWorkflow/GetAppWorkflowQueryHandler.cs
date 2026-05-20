using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Queries.GetAppWorkflow;

public sealed class GetAppWorkflowQueryHandler(OrchestrationDbContext dbContext)
    : IRequestHandler<GetAppWorkflowQuery, AppWorkflowDto?>
{
    public async Task<AppWorkflowDto?> Handle(GetAppWorkflowQuery request, CancellationToken ct)
    {
        var app = await dbContext.AppIdeas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.AppIdeaId, ct);

        if (app is null)
            return null;

        var phases = await dbContext.DeliveryPhases
            .AsNoTracking()
            .Where(x => x.AppIdeaId == request.AppIdeaId)
            .OrderBy(x => x.PhaseNumber)
            .Select(x => new DeliveryPhaseDto(
                x.Id,
                x.AppIdeaId,
                x.PhaseNumber,
                x.Title,
                x.PmPlan,
                x.Status,
                x.CoderBuildSummary,
                x.CoderBuildPassed,
                x.QaScore,
                x.QaFindings,
                x.NeedsFixBy,
                x.CreatedAtUtc,
                x.UpdatedAtUtc))
            .ToListAsync(ct);

        return new AppWorkflowDto(
            new AppIdeaDto(app.Id, app.Name, app.GeneralIdea, app.CreatedAtUtc),
            phases);
    }
}
