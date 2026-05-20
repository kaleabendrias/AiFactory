using AiFactory.Modules.Engine.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Application.Commands.DeleteCoderTask;

public sealed class DeleteCoderTaskCommandHandler(EngineDbContext dbContext)
    : IRequestHandler<DeleteCoderTaskCommand>
{
    public async Task Handle(DeleteCoderTaskCommand request, CancellationToken ct)
    {
        var entity = await dbContext.CoderTasks
            .FirstOrDefaultAsync(x => x.Id == request.TaskId, ct)
            ?? throw new KeyNotFoundException("Coder task not found.");

        dbContext.CoderTasks.Remove(entity);
        await dbContext.SaveChangesAsync(ct);
    }
}
