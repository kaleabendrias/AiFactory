using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.SubmitCoderBuild;

public sealed class SubmitCoderBuildCommandValidator : AbstractValidator<SubmitCoderBuildCommand>
{
    public SubmitCoderBuildCommandValidator()
    {
        RuleFor(x => x.PhaseId).NotEmpty();
        RuleFor(x => x.BuildSummary).NotEmpty().MaximumLength(4000);
    }
}
