using MediatR;

namespace AiFactory.Modules.Projects.Application.Commands.UpdateProductWorkItemStatus;

public sealed record UpdateProductWorkItemStatusCommand(
    Guid WorkItemId,
    string NewStatus) : IRequest;
