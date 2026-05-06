using AiFactory.Modules.Projects.Contracts;
using MediatR;

namespace AiFactory.Modules.Projects.Application.Queries.ListProductWorkItem;

public sealed record ListProductWorkItemQuery: IRequest<IReadOnlyCollection<ProductWorkItemDto>>;
