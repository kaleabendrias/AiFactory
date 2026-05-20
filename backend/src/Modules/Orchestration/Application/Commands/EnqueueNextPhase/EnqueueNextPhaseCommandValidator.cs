using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.EnqueueNextPhase;

public sealed class EnqueueNextPhaseCommandValidator : AbstractValidator<EnqueueNextPhaseCommand>
{
    public EnqueueNextPhaseCommandValidator()
    {
        RuleFor(x => x.AppIdeaId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PmPlan).NotEmpty().MaximumLength(12000);
    }
}
