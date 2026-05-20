using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;

public sealed record SubmitQaReviewCommand(Guid PhaseId, int Score, string Findings, string? IdempotencyKey)
    : IRequest<DeliveryPhaseDto>;
