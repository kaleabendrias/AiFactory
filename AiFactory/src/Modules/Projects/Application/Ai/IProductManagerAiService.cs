namespace AiFactory.Modules.Projects.Application.Ai;

public interface IProductManagerAiService
{
    Task<PmPlanResponse> GeneratePlanAsync(PmPlanRequest request, CancellationToken ct);
}
