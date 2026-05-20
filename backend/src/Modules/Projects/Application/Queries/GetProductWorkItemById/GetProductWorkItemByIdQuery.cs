using AiFactory.Modules.Projects.Contracts;
using MediatR;

namespace AiFactory.Modules.Projects.Application.Queries.GetProductWorkItemById;

public sealed record GetProductWorkItemByIdQuery(Guid Id): IRequest<ProductWorkItemDto?>;