using AiFactory.Modules.Projects.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Projects.Application.Commands.UpdateProductWorkItemStatus;

public sealed class UpdateProductWorkItemStatusCommandHandler(ProjectsDbContext dbContext)
    : IRequestHandler<UpdateProductWorkItemStatusCommand>
{
    private static readonly HashSet<string> AllowedStatuses =
    ["Draft", "Planned", "InProgress", "Done", "Cancelled"];

    public async Task Handle(UpdateProductWorkItemStatusCommand request, CancellationToken ct)
    {
        if (!AllowedStatuses.Contains(request.NewStatus))
            throw new ArgumentException("Invalid status value.");

        var entity = await dbContext.ProductWorkItems
            .FirstOrDefaultAsync(x => x.Id == request.WorkItemId, ct)
            ?? throw new KeyNotFoundException("Work item not found.");

        entity.MoveTo(request.NewStatus);
        await dbContext.SaveChangesAsync(ct);
    }
}
