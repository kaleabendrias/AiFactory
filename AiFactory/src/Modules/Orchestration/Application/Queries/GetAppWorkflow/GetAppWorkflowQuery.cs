using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Queries.GetAppWorkflow;

public sealed record GetAppWorkflowQuery(Guid AppIdeaId) : IRequest<AppWorkflowDto?>;
