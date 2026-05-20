using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Application.Queries.ListPhaseTransitions;

public sealed class ListPhaseTransitionsQueryHandler(OrchestrationDbContext dbContext)
    : IRequestHandler<ListPhaseTransitionsQuery, IReadOnlyCollection<PhaseTransitionLogDto>>
{
    public async Task<IReadOnlyCollection<PhaseTransitionLogDto>> Handle(ListPhaseTransitionsQuery request, CancellationToken ct)
    {
        return await dbContext.PhaseTransitionLogs
            .AsNoTracking()
            .Where(x => x.PhaseId == request.PhaseId)
            .OrderBy(x => x.ChangedAtUtc)
            .Select(x => new PhaseTransitionLogDto(
                x.Id,
                x.PhaseId,
                x.OldStatus,
                x.NewStatus,
                x.ChangedBy,
                x.ChangedAtUtc))
            .ToListAsync(ct);
    }
}
