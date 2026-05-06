using AiFactory.Modules.Projects.Contracts;
using MediatR;

namespace AiFactory.Modules.Projects.Application.Commands.CreateProductWorkItem;

public sealed record CreateProductWorkItemCommand(
    string Title,
    string Description
): IRequest<ProductWorkItemDto>;
