using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Queries.ListPhaseTransitions;

public sealed record ListPhaseTransitionsQuery(Guid PhaseId) : IRequest<IReadOnlyCollection<PhaseTransitionLogDto>>;
