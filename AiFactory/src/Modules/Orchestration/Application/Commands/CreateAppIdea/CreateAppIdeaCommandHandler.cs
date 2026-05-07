using AiFactory.Modules.Orchestration.Contracts;
using AiFactory.Modules.Orchestration.Domain;
using AiFactory.Modules.Orchestration.Persistence;
using MediatR;

namespace AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;

public sealed class CreateAppIdeaCommandHandler(OrchestrationDbContext dbContext)
    : IRequestHandler<CreateAppIdeaCommand, AppIdeaDto>
{
    public async Task<AppIdeaDto> Handle(CreateAppIdeaCommand request, CancellationToken ct)
    {
        var entity = AppIdea.Create(request.Name, request.GeneralIdea);
        dbContext.AppIdeas.Add(entity);
        await dbContext.SaveChangesAsync(ct);
        return new AppIdeaDto(entity.Id, entity.Name, entity.GeneralIdea, entity.CreatedAtUtc);
    }
}
