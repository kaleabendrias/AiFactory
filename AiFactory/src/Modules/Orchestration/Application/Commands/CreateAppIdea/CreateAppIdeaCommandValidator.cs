using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;

public sealed class CreateAppIdeaCommandValidator : AbstractValidator<CreateAppIdeaCommand>
{
    public CreateAppIdeaCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.GeneralIdea).NotEmpty().MinimumLength(200).MaximumLength(12000);
    }
}
