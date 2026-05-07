using AiFactory.Modules.Quality.Contracts;
using MediatR;

namespace AiFactory.Modules.Quality.Application.Commands.CreateValidationRun;

public sealed record CreateValidationRunCommand(Guid CoderTaskId, string Summary) : IRequest<ValidationRunDto>;
