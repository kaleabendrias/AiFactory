using AiFactory.Core.Security;
using AiFactory.Modules.Orchestration.Application.Commands.AdvancePhase;
using AiFactory.Modules.Orchestration.Application.Commands.CreateAppIdea;
using AiFactory.Modules.Orchestration.Application.Commands.CreatePhase;
using AiFactory.Modules.Orchestration.Application.Commands.SubmitCoderBuild;
using AiFactory.Modules.Orchestration.Application.Commands.SubmitQaReview;
using AiFactory.Modules.Orchestration.Persistence;
using AiFactory.Modules.Orchestration.Services;
using Microsoft.EntityFrameworkCore;

namespace AiFactory.Modules.Orchestration.Tests;

public sealed class WorkflowHandlerTests
{
    [Fact]
    public async Task FullLifecycle_AppIdea_To_AdvancePhase_Succeeds()
    {
        await using var fx = new WorkflowFixture();

        var app = await fx.CreateAppIdea.Handle(
            new CreateAppIdeaCommand("App1", new string('x', 250), "idem-app-1"),
            CancellationToken.None);

        var phase = await fx.CreatePhase.Handle(
            new CreatePhaseCommand(app.Id, 1, "Phase 1", "Plan body", "idem-phase-1"),
            CancellationToken.None);

        await fx.SubmitCoderBuild.Handle(
            new SubmitCoderBuildCommand(phase.Id, "Built ok", true, "idem-build-1"),
            CancellationToken.None);

        await fx.SubmitQaReview.Handle(
            new SubmitQaReviewCommand(phase.Id, 90, "Looks good", "idem-qa-1"),
            CancellationToken.None);

        var advanced = await fx.AdvancePhase.Handle(
            new AdvancePhaseCommand(phase.Id, "idem-adv-1"),
            CancellationToken.None);

        Assert.Equal("Completed", advanced.Status);

        var transitions = await fx.Db.PhaseTransitionLogs
            .Where(x => x.PhaseId == phase.Id)
            .OrderBy(x => x.ChangedAtUtc)
            .ToListAsync();

        Assert.Collection(transitions,
            t => Assert.Equal("Built", t.NewStatus),
            t => Assert.Equal("QaPassed", t.NewStatus),
            t => Assert.Equal("Completed", t.NewStatus));
    }

    [Fact]
    public async Task AdvancePhase_BeforeQaPass_Throws()
    {
        await using var fx = new WorkflowFixture();

        var app = await fx.CreateAppIdea.Handle(
            new CreateAppIdeaCommand("App", new string('y', 250), "i1"),
            CancellationToken.None);
        var phase = await fx.CreatePhase.Handle(
            new CreatePhaseCommand(app.Id, 1, "P1", "plan", "i2"),
            CancellationToken.None);
        await fx.SubmitCoderBuild.Handle(
            new SubmitCoderBuildCommand(phase.Id, "ok", true, "i3"),
            CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.AdvancePhase.Handle(new AdvancePhaseCommand(phase.Id, "i4"), CancellationToken.None));
    }

    [Fact]
    public async Task QaLowScore_RoutesFixToPm()
    {
        await using var fx = new WorkflowFixture();
        var app = await fx.CreateAppIdea.Handle(new CreateAppIdeaCommand("A", new string('z', 250), "a"), CancellationToken.None);
        var phase = await fx.CreatePhase.Handle(new CreatePhaseCommand(app.Id, 1, "P", "plan", "b"), CancellationToken.None);
        await fx.SubmitCoderBuild.Handle(new SubmitCoderBuildCommand(phase.Id, "ok", true, "c"), CancellationToken.None);

        var reviewed = await fx.SubmitQaReview.Handle(
            new SubmitQaReviewCommand(phase.Id, 30, "Spec divergence", "d"),
            CancellationToken.None);

        Assert.Equal("NeedsFix", reviewed.Status);
        Assert.Equal("PM", reviewed.NeedsFixBy);
    }

    [Fact]
    public async Task IdempotencyKey_Replay_ReturnsCachedResponse()
    {
        await using var fx = new WorkflowFixture();

        var first = await fx.CreateAppIdea.Handle(
            new CreateAppIdeaCommand("App-Idem", new string('a', 250), "dup-key-1"),
            CancellationToken.None);

        var replay = await fx.CreateAppIdea.Handle(
            new CreateAppIdeaCommand("App-Idem-DIFFERENT", new string('b', 250), "dup-key-1"),
            CancellationToken.None);

        Assert.Equal(first.Id, replay.Id);
        Assert.Equal(first.Name, replay.Name);
        Assert.Equal(1, await fx.Db.AppIdeas.CountAsync());
    }

    [Fact]
    public async Task CreatePhase_BeforePreviousCompleted_Throws()
    {
        await using var fx = new WorkflowFixture();
        var app = await fx.CreateAppIdea.Handle(new CreateAppIdeaCommand("A", new string('a', 250), "k1"), CancellationToken.None);
        await fx.CreatePhase.Handle(new CreatePhaseCommand(app.Id, 1, "P1", "plan", "k2"), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fx.CreatePhase.Handle(new CreatePhaseCommand(app.Id, 2, "P2", "plan", "k3"), CancellationToken.None));
    }
}

internal sealed class TestCurrentUser : ICurrentUser
{
    public bool IsAuthenticated => true;
    public string? Subject => "test-subject";
    public string? UserName => "test-user";
    public IReadOnlyCollection<string> Roles => new[] { "Admin" };
}

internal sealed class WorkflowFixture : IAsyncDisposable
{
    public OrchestrationDbContext Db { get; }
    public CreateAppIdeaCommandHandler CreateAppIdea { get; }
    public CreatePhaseCommandHandler CreatePhase { get; }
    public SubmitCoderBuildCommandHandler SubmitCoderBuild { get; }
    public SubmitQaReviewCommandHandler SubmitQaReview { get; }
    public AdvancePhaseCommandHandler AdvancePhase { get; }

    public WorkflowFixture()
    {
        var options = new DbContextOptionsBuilder<OrchestrationDbContext>()
            .UseInMemoryDatabase($"orch-{Guid.NewGuid()}")
            .Options;
        Db = new OrchestrationDbContext(options);

        var idem = new WorkflowIdempotencyService(Db);
        var audit = new PhaseTransitionAuditService(Db);
        var user = new TestCurrentUser();

        CreateAppIdea = new CreateAppIdeaCommandHandler(Db, idem);
        CreatePhase = new CreatePhaseCommandHandler(Db, idem);
        SubmitCoderBuild = new SubmitCoderBuildCommandHandler(Db, idem, audit, user);
        SubmitQaReview = new SubmitQaReviewCommandHandler(Db, idem, audit, user);
        AdvancePhase = new AdvancePhaseCommandHandler(Db, idem, audit, user);
    }

    public async ValueTask DisposeAsync() => await Db.DisposeAsync();
}
