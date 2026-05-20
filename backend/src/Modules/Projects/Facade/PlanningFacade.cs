using AiFactory.Core.Contracts.V1;
using AiFactory.Modules.Projects.Application.Commands.CreateProductWorkItem;
using AiFactory.Modules.Projects.Application.Queries.GetProductWorkItemById;
using MediatR;

namespace AiFactory.Modules.Projects.Facade;

public sealed class PlanningFacade(ISender sender) : IPlanningFacade
{
    public async Task<WorkPlanV1> CreatePlanAsync(string title, string description, CancellationToken ct)
    {
        var dto = await sender.Send(new CreateProductWorkItemCommand(title, description), ct);
        return new WorkPlanV1(dto.Id, dto.Title, dto.Description, dto.Status, dto.CreatedBy, dto.CreatedAtUtc);
    }

    public async Task<WorkPlanV1?> GetPlanAsync(Guid workItemId, CancellationToken ct)
    {
        var dto = await sender.Send(new GetProductWorkItemByIdQuery(workItemId), ct);
        return dto is null
            ? null
            : new WorkPlanV1(dto.Id, dto.Title, dto.Description, dto.Status, dto.CreatedBy, dto.CreatedAtUtc);
    }
}
