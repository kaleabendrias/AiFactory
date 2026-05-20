using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.MarkFixDone;

public sealed class MarkFixDoneCommandValidator : AbstractValidator<MarkFixDoneCommand>
{
    public MarkFixDoneCommandValidator()
    {
        RuleFor(x => x.PhaseId).NotEmpty();
        RuleFor(x => x.FixedBy).NotEmpty().Must(v => v is "PM" or "Coder");
        RuleFor(x => x.FixSummary).NotEmpty().MaximumLength(4000);
    }
}
