using AiFactory.Modules.Engine.Contracts;
using MediatR;

namespace AiFactory.Modules.Engine.Application.Commands.CreateCoderTask;

public sealed record CreateCoderTaskCommand(
    string Title,
    string Description,
    string AcceptanceCriteria) : IRequest<CoderTaskDto>;
