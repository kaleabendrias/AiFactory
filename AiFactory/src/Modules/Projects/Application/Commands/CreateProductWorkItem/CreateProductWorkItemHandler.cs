using System.Reflection.Metadata;
using AiFactory.Core.Security;
using AiFactory.Modules.Projects.Contracts;
using AiFactory.Modules.Projects.Domain;
using AiFactory.Modules.Projects.Persistence;
using MediatR;

namespace AiFactory.Modules.Projects.Application.Commands.CreateProductWorkItem;

public sealed class CreateProductWorkItemCommandHandler(
    ProjectsDbContext dbContext,
    ICurrentUser currentUser):
    IRequestHandler<CreateProductWorkItemCommand, ProductWorkItemDto>
    {
        public async Task<ProductWorkItemDto> Handle(CreateProductWorkItemCommand request, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
                throw new ArgumentException("Title is Required");
            if (string.IsNullOrWhiteSpace(request.Description))
                throw new ArgumentException("Title is Required");
            if (string.IsNullOrWhiteSpace(currentUser.UserName))
                throw new UnauthorizedAccessException("User Context missing");
            
            var item = ProductWorkItem.Create(request.Title, request.Description, currentUser.UserName);
            dbContext.ProductWorkItems.Add(item);
            await dbContext.SaveChangesAsync(ct);

            return new ProductWorkItemDto(
                item.Id,
                item.Title,
                item.Description,
                item.Status,
                item.CreatedBy,
                item.CreatedAtUtc
            );
        }
}
