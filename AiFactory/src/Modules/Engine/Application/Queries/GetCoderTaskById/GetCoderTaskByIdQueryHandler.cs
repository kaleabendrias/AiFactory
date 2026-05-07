using AiFactory.Modules.Engine.Contracts;
using AiFactory.Modules.Engine.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Application.Queries.GetCoderTaskById;

public sealed class GetCoderTaskByIdQueryHandler(EngineDbContext dbContext)
    : IRequestHandler<GetCoderTaskByIdQuery, CoderTaskDto?>
{
    public async Task<CoderTaskDto?> Handle(GetCoderTaskByIdQuery request, CancellationToken ct)
    {
        return await dbContext.CoderTasks
            .AsNoTracking()
            .Where(x => x.Id == request.TaskId)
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
            .FirstOrDefaultAsync(ct);
    }
}
