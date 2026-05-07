using AiFactory.Modules.Engine.Contracts;
using AiFactory.Modules.Engine.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Application.Queries.ListCoderTasks;

public sealed class ListCoderTasksQueryHandler(EngineDbContext dbContext)
    : IRequestHandler<ListCoderTasksQuery, IReadOnlyCollection<CoderTaskDto>>
{
    public async Task<IReadOnlyCollection<CoderTaskDto>> Handle(ListCoderTasksQuery request, CancellationToken ct)
    {
        return await dbContext.CoderTasks
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new CoderTaskDto(
                x.Id,
                x.WorkItemId,
                x.Title,
                x.Description,
                x.AcceptanceCriteria,
                x.Status,
                x.OutputPath,
                x.CreatedBy,
                x.CreatedAtUtc,
                x.UpdatedAtUtc))
            .ToListAsync(ct);
    }
}
