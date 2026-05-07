using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.StartDeliveryWorkflow;

public sealed class StartDeliveryWorkflowCommandValidator : AbstractValidator<StartDeliveryWorkflowCommand>
{
    public StartDeliveryWorkflowCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.AcceptanceCriteria).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.ValidationSummary).NotEmpty().MaximumLength(1000);
    }
}
