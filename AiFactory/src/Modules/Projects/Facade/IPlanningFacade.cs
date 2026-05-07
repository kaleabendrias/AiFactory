using AiFactory.Core.Contracts.V1;

namespace AiFactory.Modules.Projects.Facade;

public interface IPlanningFacade
{
    Task<WorkPlanV1> CreatePlanAsync(string title, string description, CancellationToken ct);
    Task<WorkPlanV1?> GetPlanAsync(Guid workItemId, CancellationToken ct);
}
