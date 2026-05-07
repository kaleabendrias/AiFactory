using AiFactory.Modules.Engine.Contracts;
using MediatR;

namespace AiFactory.Modules.Engine.Application.Queries.GetCoderTaskById;

public sealed record GetCoderTaskByIdQuery(Guid TaskId) : IRequest<CoderTaskDto?>;
