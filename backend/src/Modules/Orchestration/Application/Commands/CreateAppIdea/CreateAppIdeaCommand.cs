using AiFactory.Modules.Orchestration.Contracts;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;

public sealed record CreateAppIdeaCommand(string Name, string GeneralIdea, string? IdempotencyKey) : IRequest<AppIdeaDto>;
