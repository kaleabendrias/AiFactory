using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Orchestration.Services;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;

public sealed class CreateAppIdeaCommandHandler(
    OrchestrationDbContext dbContext,
    IWorkflowIdempotencyService idempotencyService)
    : IRequestHandler<CreateAppIdeaCommand, AppIdeaDto>
{
    public async Task<AppIdeaDto> Handle(CreateAppIdeaCommand request, CancellationToken ct)
    {
        var cached = await idempotencyService.TryGetAsync<AppIdeaDto>(request.IdempotencyKey ?? string.Empty, "CreateAppIdea", ct);
        if (cached is not null)
            return cached;

        var entity = AppIdea.Create(request.Name, request.GeneralIdea);
        dbContext.AppIdeas.Add(entity);
        await dbContext.SaveChangesAsync(ct);
        var response = new AppIdeaDto(entity.Id, entity.Name, entity.GeneralIdea, entity.CreatedAtUtc);
        await idempotencyService.SaveAsync(request.IdempotencyKey ?? string.Empty, "CreateAppIdea", response, ct);
        return response;
    }
}
