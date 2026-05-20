using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.EnqueueNextPhase;

public sealed record EnqueueNextPhaseCommand(
    Guid AppIdeaId,
    string Title,
    string PmPlan,
    string? IdempotencyKey) : IRequest<DeliveryPhaseDto>;
