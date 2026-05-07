using AiFactory.Modules.Engine.Facade;
using AiFactory.Modules.Projects.Facade;
using AiFactory.Modules.Quality.Facade;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.StartDeliveryWorkflow;

public sealed class StartDeliveryWorkflowCommandHandler(
    IPlanningFacade planningFacade,
    ICodeGenerationFacade codeGenerationFacade,
    IValidationFacade validationFacade)
    : IRequestHandler<StartDeliveryWorkflowCommand, StartDeliveryWorkflowResult>
{
    public async Task<StartDeliveryWorkflowResult> Handle(StartDeliveryWorkflowCommand request, CancellationToken ct)
    {
        var plan = await planningFacade.CreatePlanAsync(request.Title, request.Description, ct);

        var codingTask = await codeGenerationFacade.CreateCodingTaskAsync(
            plan,
            request.AcceptanceCriteria,
            ct);

        var validation = await validationFacade.StartValidationAsync(
            codingTask.CoderTaskId,
            request.ValidationSummary,
            ct);

        return new StartDeliveryWorkflowResult(
            plan.WorkItemId,
            codingTask.CoderTaskId,
            validation.ValidationRunId,
            "Started");
    }
}
