using AiFactory.Modules.Projects.Contracts;
using AiFactory.Modules.Projects.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Projects.Application.Queries.ListProductWorkItem;

public sealed class ListProductWorkItemHandler(ProjectsDbContext dbcontext): 
IRequestHandler<ListProductWorkItemQuery, IReadOnlyCollection<ProductWorkItemDto>>
{
    public async Task<IReadOnlyCollection<ProductWorkItemDto>> Handle(ListProductWorkItemQuery request, CancellationToken ct)
    {
        return await dbcontext.ProductWorkItems
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ProductWorkItemDto(
                x.Id,
                x.Title,
                x.Description,
                x.Status,
                x.CreatedBy,
                x.CreatedAtUtc
            )).ToListAsync(ct);
    }
}