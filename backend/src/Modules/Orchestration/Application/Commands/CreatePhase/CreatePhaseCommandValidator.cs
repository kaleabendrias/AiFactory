using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;

public sealed class CreatePhaseCommandValidator : AbstractValidator<CreatePhaseCommand>
{
    public CreatePhaseCommandValidator()
    {
        RuleFor(x => x.AppIdeaId).NotEmpty();
        RuleFor(x => x.PhaseNumber).GreaterThan(0);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PmPlan).NotEmpty().MaximumLength(12000);
    }
}
