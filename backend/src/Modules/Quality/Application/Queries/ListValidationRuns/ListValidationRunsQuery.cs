using AiFactory.Modules.Quality.Contracts;
using MediatR;

namespace AiFactory.Modules.Quality.Application.Queries.ListValidationRuns;

public sealed record ListValidationRunsQuery : IRequest<IReadOnlyCollection<ValidationRunDto>>;
