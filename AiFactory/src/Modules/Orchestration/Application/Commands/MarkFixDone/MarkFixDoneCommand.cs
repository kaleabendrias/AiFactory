using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.MarkFixDone;

public sealed record MarkFixDoneCommand(
    Guid PhaseId,
    string FixedBy,
    string FixSummary,
    string? IdempotencyKey) : IRequest<DeliveryPhaseDto>;
