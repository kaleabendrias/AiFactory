using FluentValidation;

namespace AiFactory.Modules.Projects.Application.Commands.CreateProductWorkItem;

public sealed class CreateProductWorkItemCommandValidator : AbstractValidator<CreateProductWorkItemCommand>
{
    public CreateProductWorkItemCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
    }
}
