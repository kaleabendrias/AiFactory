using AiFactory.Core.Contracts.V1;

namespace AiFactory.Modules.Quality.Facade;

public interface IValidationFacade
{
    Task<ValidationReportV1> StartValidationAsync(Guid coderTaskId, string summary, CancellationToken ct);
}
