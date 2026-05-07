using AiFactory.Modules.Engine.Contracts;
using MediatR;

namespace AiFactory.Modules.Engine.Application.Queries.ListCoderTasks;

public sealed record ListCoderTasksQuery : IRequest<IReadOnlyCollection<CoderTaskDto>>;
