using FluentValidation;

namespace AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;

public sealed class SubmitQaReviewCommandValidator : AbstractValidator<SubmitQaReviewCommand>
{
    public SubmitQaReviewCommandValidator()
    {
        RuleFor(x => x.PhaseId).NotEmpty();
        RuleFor(x => x.Score).InclusiveBetween(0, 100);
        RuleFor(x => x.Findings).NotEmpty().MaximumLength(4000);
    }
}
