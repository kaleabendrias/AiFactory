using FluentValidation;

namespace AiFactory.Modules.Engine.Application.Commands.UpdateCoderTask;

public sealed class UpdateCoderTaskCommandValidator : AbstractValidator<UpdateCoderTaskCommand>
{
    public UpdateCoderTaskCommandValidator()
    {
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.AcceptanceCriteria).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Status).NotEmpty().MaximumLength(40);
        RuleFor(x => x.OutputPath).MaximumLength(800);
    }
}
