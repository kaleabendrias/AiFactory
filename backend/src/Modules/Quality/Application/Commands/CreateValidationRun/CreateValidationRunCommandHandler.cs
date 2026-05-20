using AiFactory.Modules.Quality.Contracts;
using AiFactory.Modules.Quality.Domain;
using AiFactory.Modules.Quality.Persistence;
using MediatR;

namespace AiFactory.Modules.Quality.Application.Commands.CreateValidationRun;

public sealed class CreateValidationRunCommandHandler(QualityDbContext dbContext)
    : IRequestHandler<CreateValidationRunCommand, ValidationRunDto>
{
    public async Task<ValidationRunDto> Handle(CreateValidationRunCommand request, CancellationToken ct)
    {
        var entity = ValidationRun.Create(request.CoderTaskId, request.Summary);
        dbContext.ValidationRuns.Add(entity);
        await dbContext.SaveChangesAsync(ct);

        return new ValidationRunDto(entity.Id, entity.CoderTaskId, entity.Status, entity.Summary, entity.CreatedAtUtc);
    }
}
