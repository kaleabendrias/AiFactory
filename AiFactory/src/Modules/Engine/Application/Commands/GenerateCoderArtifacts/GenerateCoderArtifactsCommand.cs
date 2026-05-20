using MediatR;

namespace AiFactory.Modules.Engine.Application.Commands.GenerateCoderArtifacts;

public sealed record GenerateCoderArtifactsCommand(Guid TaskId) : IRequest<GenerateCoderArtifactsResult>;

public sealed record GenerateCoderArtifactsResult(string OutputRoot, IReadOnlyCollection<string> WrittenFiles);
