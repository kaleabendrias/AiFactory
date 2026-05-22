using System.Text.Json.Serialization;
using AiFactory.Core.Ai;

namespace AiFactory.Modules.Projects.Application.Ai;

public sealed record PmPlanRequest(string FeatureName, string Context);

public sealed record PmPlanResponse(
    string Title,
    string Description,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string> SecurityRequirements,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string> LoggingRequirements,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string> MiddlewareRequirements,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string> AcceptanceCriteria,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string> Tickets,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string>? FolderStructure = null);
