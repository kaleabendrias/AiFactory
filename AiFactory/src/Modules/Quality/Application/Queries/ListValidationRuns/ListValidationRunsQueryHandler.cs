using AiFactory.Modules.Quality.Contracts;
using AiFactory.Modules.Quality.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Quality.Application.Queries.ListValidationRuns;

public sealed class ListValidationRunsQueryHandler(QualityDbContext dbContext)
    : IRequestHandler<ListValidationRunsQuery, IReadOnlyCollection<ValidationRunDto>>
{
    public async Task<IReadOnlyCollection<ValidationRunDto>> Handle(ListValidationRunsQuery request, CancellationToken ct)
    {
        return await dbContext.ValidationRuns
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ValidationRunDto(x.Id, x.CoderTaskId, x.Status, x.Summary, x.CreatedAtUtc))
            .ToListAsync(ct);
    }
}
