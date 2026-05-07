using FluentValidation;

namespace AiFactory.Modules.Projects.Application.Commands.UpdateProductWorkItemStatus;

public sealed class UpdateProductWorkItemStatusCommandValidator : AbstractValidator<UpdateProductWorkItemStatusCommand>
{
    public UpdateProductWorkItemStatusCommandValidator()
    {
        RuleFor(x => x.WorkItemId).NotEmpty();
        RuleFor(x => x.NewStatus).NotEmpty().MaximumLength(40);
    }
}
