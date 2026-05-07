using AiFactory.Core.Contracts.V1;

namespace AiFactory.Modules.Engine.Facade;

public interface ICodeGenerationFacade
{
    Task<CodingTaskV1> CreateCodingTaskAsync(WorkPlanV1 plan, string acceptanceCriteria, CancellationToken ct);
    Task<IReadOnlyCollection<CodingTaskV1>> ListCodingTasksAsync(CancellationToken ct);
}
