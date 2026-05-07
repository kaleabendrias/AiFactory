using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.StartDeliveryWorkflow;

public sealed record StartDeliveryWorkflowCommand(
    string Title,
    string Description,
    string AcceptanceCriteria,
    string ValidationSummary) : IRequest<StartDeliveryWorkflowResult>;

public sealed record StartDeliveryWorkflowResult(
    Guid WorkItemId,
    Guid CoderTaskId,
    Guid ValidationRunId,
    string WorkflowStatus);
