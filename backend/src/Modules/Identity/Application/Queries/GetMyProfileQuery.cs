using AiFactory.Infra.Identity.Contracts;
using MediatR;

namespace AiFactory.Modules.Identity.Application.Queries;

public sealed record GetMyProfileQuery: IRequest<MyProfileDto>;