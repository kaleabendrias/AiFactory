using AiFactory.Modules.Orchestration.Domain;

namespace AiFactory.Modules.Orchestration.Tests;

public sealed class DeliveryPhaseTests
{
    [Fact]
    public void QaPass_ShouldSetQaPassedStatus()
    {
        var phase = DeliveryPhase.Create(Guid.NewGuid(), 1, "P1", "Plan");
        phase.SubmitCoderBuild("Build ok", true);

        phase.SubmitQaReview(85, "Looks good");

        Assert.Equal("QaPassed", phase.Status);
        Assert.Null(phase.NeedsFixBy);
    }

    [Fact]
    public void QaLowScore_ShouldRouteToPm()
    {
        var phase = DeliveryPhase.Create(Guid.NewGuid(), 1, "P1", "Plan");
        phase.SubmitCoderBuild("Build ok", true);

        phase.SubmitQaReview(40, "Design mismatch");

        Assert.Equal("NeedsFix", phase.Status);
        Assert.Equal("PM", phase.NeedsFixBy);
    }

    [Fact]
    public void QaMidScore_ShouldRouteToCoder()
    {
        var phase = DeliveryPhase.Create(Guid.NewGuid(), 1, "P1", "Plan");
        phase.SubmitCoderBuild("Build ok", true);

        phase.SubmitQaReview(70, "Bug remains");

        Assert.Equal("NeedsFix", phase.Status);
        Assert.Equal("Coder", phase.NeedsFixBy);
    }

    [Fact]
    public void AdvanceWithoutQaPass_ShouldThrow()
    {
        var phase = DeliveryPhase.Create(Guid.NewGuid(), 1, "P1", "Plan");
        phase.SubmitCoderBuild("Build ok", true);

        Assert.Throws<InvalidOperationException>(() => phase.MarkReadyForNextPhase());
    }

    [Fact]
    public void MarkFixDoneByCoder_ShouldReturnToBuilt()
    {
        var phase = DeliveryPhase.Create(Guid.NewGuid(), 1, "P1", "Plan");
        phase.SubmitCoderBuild("Build ok", true);
        phase.SubmitQaReview(70, "Bug remains");

        phase.MarkFixDoneByCoder("Fixed bug");

        Assert.Equal("Built", phase.Status);
        Assert.Null(phase.NeedsFixBy);
    }
}
