using MediatR;

namespace AiFactory.Modules.Engine.Application.Commands.DeleteCoderTask;

public sealed record DeleteCoderTaskCommand(Guid TaskId) : IRequest;
