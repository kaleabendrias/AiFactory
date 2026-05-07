using FluentValidation;

namespace AiFactory.Modules.Engine.Application.Commands.CreateCoderTask;

public sealed class CreateCoderTaskCommandValidator : AbstractValidator<CreateCoderTaskCommand>
{
    public CreateCoderTaskCommandValidator()
    {
        RuleFor(x => x.WorkItemId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.AcceptanceCriteria).NotEmpty().MaximumLength(4000);
    }
}
