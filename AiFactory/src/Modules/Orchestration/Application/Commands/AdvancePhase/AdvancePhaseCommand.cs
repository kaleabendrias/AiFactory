using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.AdvancePhase;

public sealed record AdvancePhaseCommand(Guid PhaseId, string? IdempotencyKey) : IRequest<DeliveryPhaseDto>;
