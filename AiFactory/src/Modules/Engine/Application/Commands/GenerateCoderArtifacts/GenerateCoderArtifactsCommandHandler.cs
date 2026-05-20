using AiFactory.Core.Storage;
using AiFactory.Modules.Engine.Application.Ai;
using AiFactory.Modules.Engine.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Engine.Application.Commands.GenerateCoderArtifacts;

public sealed class GenerateCoderArtifactsCommandHandler(
    EngineDbContext dbContext,
    ICodeGenerationAiService aiService,
    ICodeArtifactStore artifactStore)
    : IRequestHandler<GenerateCoderArtifactsCommand, GenerateCoderArtifactsResult>
{
    public async Task<GenerateCoderArtifactsResult> Handle(GenerateCoderArtifactsCommand request, CancellationToken ct)
    {
        var task = await dbContext.CoderTasks
            .FirstOrDefaultAsync(x => x.Id == request.TaskId, ct)
            ?? throw new KeyNotFoundException("Coder task not found.");

        var summary = $"Title: {task.Title}\nDescription: {task.Description}\nAcceptance: {task.AcceptanceCriteria}";
        var generated = await aiService.GenerateArtifactsAsync(summary, ct);

        var writeResult = await artifactStore.WriteArtifactsAsync(
            new CodeArtifactWriteRequest(task.Id.ToString("N"), generated.Files),
            ct);

        task.Update(task.Title, task.Description, task.AcceptanceCriteria, "Generated", writeResult.RootPath);
        await dbContext.SaveChangesAsync(ct);

        return new GenerateCoderArtifactsResult(writeResult.RootPath, writeResult.WrittenFiles);
    }
}
