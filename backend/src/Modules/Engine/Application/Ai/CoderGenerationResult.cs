using System.Text.Json.Serialization;
using AiFactory.Core.Ai;
using AiFactory.Core.Storage;

namespace AiFactory.Modules.Engine.Application.Ai;

public sealed record CoderGenerationResult(
    IReadOnlyCollection<GeneratedFile> Files,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string>? Notes,
    [property: JsonConverter(typeof(StringOrObjectListConverter))] IReadOnlyCollection<string>? Assumptions);
