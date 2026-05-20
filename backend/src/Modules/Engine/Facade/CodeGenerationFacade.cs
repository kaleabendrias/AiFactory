using AiFactory.Core.Contracts.V1;
using AiFactory.Modules.Engine.Application.Commands.CreateCoderTask;
using AiFactory.Modules.Engine.Application.Queries.ListCoderTasks;
using MediatR;

namespace AiFactory.Modules.Engine.Facade;

public sealed class CodeGenerationFacade(ISender sender) : ICodeGenerationFacade
{
    public async Task<CodingTaskV1> CreateCodingTaskAsync(WorkPlanV1 plan, string acceptanceCriteria, CancellationToken ct)
    {
        var dto = await sender.Send(new CreateCoderTaskCommand(plan.WorkItemId, plan.Title, plan.Description, acceptanceCriteria), ct);
        return new CodingTaskV1(dto.Id, dto.WorkItemId, dto.Title, dto.Description, dto.AcceptanceCriteria, dto.Status, dto.CreatedBy, dto.CreatedAtUtc);
    }

    public async Task<IReadOnlyCollection<CodingTaskV1>> ListCodingTasksAsync(CancellationToken ct)
    {
        var items = await sender.Send(new ListCoderTasksQuery(), ct);
        return items.Select(dto => new CodingTaskV1(dto.Id, dto.WorkItemId, dto.Title, dto.Description, dto.AcceptanceCriteria, dto.Status, dto.CreatedBy, dto.CreatedAtUtc)).ToArray();
    }
}
