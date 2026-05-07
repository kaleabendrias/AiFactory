using AiFactory.Core.Security;
using AiFactory.Modules.Engine.Contracts;
using AiFactory.Modules.Engine.Domain;
using AiFactory.Modules.Engine.Persistence;
using MediatR;

namespace AiFactory.Modules.Engine.Application.Commands.CreateCoderTask;

public sealed class CreateCoderTaskCommandHandler(EngineDbContext dbContext, ICurrentUser currentUser)
    : IRequestHandler<CreateCoderTaskCommand, CoderTaskDto>
{
    public async Task<CoderTaskDto> Handle(CreateCoderTaskCommand request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserName))
            throw new UnauthorizedAccessException("User context missing.");

        var entity = CoderTask.Create(request.WorkItemId, request.Title, request.Description, request.AcceptanceCriteria, currentUser.UserName);

        dbContext.CoderTasks.Add(entity);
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
