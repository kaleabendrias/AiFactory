using AiFactory.Modules.Engine.Contracts;
using AiFactory.Modules.Engine.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Application.Commands.UpdateCoderTask;

public sealed class UpdateCoderTaskCommandHandler(EngineDbContext dbContext)
    : IRequestHandler<UpdateCoderTaskCommand, CoderTaskDto>
{
    public async Task<CoderTaskDto> Handle(UpdateCoderTaskCommand request, CancellationToken ct)
    {
        var entity = await dbContext.CoderTasks
            .FirstOrDefaultAsync(x => x.Id == request.TaskId, ct)
            ?? throw new KeyNotFoundException("Coder task not found.");

        entity.Update(request.Title, request.Description, request.AcceptanceCriteria, request.Status, request.OutputPath);
        await dbContext.SaveChangesAsync(ct);

        return new CoderTaskDto(
            entity.Id,
            entity.WorkItemId,
            entity.Title,
            entity.Description,
            entity.AcceptanceCriteria,
            entity.Status,
            entity.OutputPath,
            entity.CreatedBy,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc);
    }
}
