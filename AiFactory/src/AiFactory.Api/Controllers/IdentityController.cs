using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using AiFactory.Modules.Identity.Application.Queries;
using Microsoft.AspNetCore.Authorization;

[ApiController]
[Route("api/identity")]
[Authorize]
public sealed class IdentityController(ISender sender) : ControllerBase
{
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await sender.Send(new GetMyProfileQuery(), ct);
        return Ok(result);
    }
}