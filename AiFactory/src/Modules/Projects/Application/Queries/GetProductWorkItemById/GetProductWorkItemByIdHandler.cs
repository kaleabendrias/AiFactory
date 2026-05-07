using AiFactory.Modules.Projects.Contracts;
using AiFactory.Modules.Projects.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Projects.Application.Queries.GetProductWorkItemById;

public sealed class GetProductWorkItemByIdHandler(ProjectsDbContext dbContext): 
    IRequestHandler<GetProductWorkItemByIdQuery, ProductWorkItemDto?>
{
    public async Task<ProductWorkItemDto?> Handle(GetProductWorkItemByIdQuery request, CancellationToken ct)
    {
        return await dbContext.ProductWorkItems
            .AsNoTracking()
            .Where(x => x.Id == request.Id)
            .Select(x => new ProductWorkItemDto(
                x.Id,
                x.Title,
                x.Description,
                x.Status,
                x.CreatedBy,
                x.CreatedAtUtc))
            .FirstOrDefaultAsync(ct);
    }
}