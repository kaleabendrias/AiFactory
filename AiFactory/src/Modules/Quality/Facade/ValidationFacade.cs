using AiFactory.Core.Contracts.V1;
using AiFactory.Modules.Quality.Application.Commands.CreateValidationRun;
using MediatR;

namespace AiFactory.Modules.Quality.Facade;

public sealed class ValidationFacade(ISender sender) : IValidationFacade
{
    public async Task<ValidationReportV1> StartValidationAsync(Guid coderTaskId, string summary, CancellationToken ct)
    {
        var dto = await sender.Send(new CreateValidationRunCommand(coderTaskId, summary), ct);
        return new ValidationReportV1(dto.Id, dto.CoderTaskId, dto.Status, dto.Summary, dto.CreatedAtUtc);
    }
}
