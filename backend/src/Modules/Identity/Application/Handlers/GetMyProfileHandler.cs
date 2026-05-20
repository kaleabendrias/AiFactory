using AiFactory.Core.Security;
using AiFactory.Infra.Identity.Contracts;
using AiFactory.Modules.Identity.Application.Queries;
using MediatR;

namespace AiFactory.Modules.Identity.Application.Handlers;

public sealed class GetMyProfileHandler(ICurrentUser currentUser): IRequestHandler<GetMyProfileQuery, MyProfileDto>
{
    public Task<MyProfileDto> Handle(GetMyProfileQuery request, CancellationToken ct)
    {
        var response = new MyProfileDto(
            currentUser.Subject,
            currentUser.UserName,
            currentUser.Roles
        );
        return Task.FromResult(response);
    }   
}