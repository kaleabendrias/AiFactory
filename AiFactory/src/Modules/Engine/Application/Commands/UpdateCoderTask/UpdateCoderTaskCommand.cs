using AiFactory.Modules.Engine.Contracts;
using MediatR;

namespace AiFactory.Modules.Engine.Application.Commands.UpdateCoderTask;

public sealed record UpdateCoderTaskCommand(
    Guid TaskId,
    string Title,
    string Description,
    string AcceptanceCriteria,
    string Status,
    string? OutputPath) : IRequest<CoderTaskDto>;
