using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.SubmitCoderBuild;

public sealed record SubmitCoderBuildCommand(Guid PhaseId, string BuildSummary, bool BuildPassed, string? IdempotencyKey)
    : IRequest<DeliveryPhaseDto>;
