using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;

public sealed record CreatePhaseCommand(Guid AppIdeaId, int PhaseNumber, string Title, string PmPlan, string? IdempotencyKey)
    : IRequest<DeliveryPhaseDto>;
