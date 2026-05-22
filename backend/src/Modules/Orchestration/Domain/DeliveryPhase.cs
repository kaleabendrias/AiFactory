namespace AiFactory.Modules.Orchestration.Domain;

public sealed class DeliveryPhase
{
    public Guid Id { get; private set; }
    public Guid AppIdeaId { get; private set; }
    public int PhaseNumber { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string PmPlan { get; private set; } = string.Empty;
    public string Status { get; private set; } = "Planned";
    public string? CoderBuildSummary { get; private set; }
    public bool CoderBuildPassed { get; private set; }
    public int? QaScore { get; private set; }
    public string? QaFindings { get; private set; }
    public string? NeedsFixBy { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private DeliveryPhase() { }

    public static DeliveryPhase Create(Guid appIdeaId, int phaseNumber, string title, string pmPlan)
    {
        var now = DateTimeOffset.UtcNow;
        return new DeliveryPhase
        {
            Id = Guid.NewGuid(),
            AppIdeaId = appIdeaId,
            PhaseNumber = phaseNumber,
            Title = title.Trim(),
            PmPlan = pmPlan.Trim(),
            Status = "Planned",
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
    }

    public void UpdatePmPlan(string newPlan)
    {
        if (string.IsNullOrWhiteSpace(newPlan)) return;
        PmPlan = newPlan.Trim();
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void SubmitCoderBuild(string summary, bool passed)
    {
        if (Status is not ("Planned" or "NeedsCoderFix"))
            throw new InvalidOperationException(
                $"Coder build cannot be submitted from status '{Status}'. Allowed: Planned, NeedsCoderFix.");

        CoderBuildSummary = summary.Trim();
        CoderBuildPassed = passed;
        Status = passed ? "Built" : "NeedsCoderFix";
        NeedsFixBy = passed ? null : "Coder";
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void SubmitQaReview(int score, string findings)
    {
        if (Status is not ("Built" or "NeedsFix"))
            throw new InvalidOperationException(
                $"QA review cannot be submitted from status '{Status}'. Allowed: Built, NeedsFix.");

        QaScore = score;
        QaFindings = findings.Trim();

        if (score >= 80)
        {
            Status = "QaPassed";
            NeedsFixBy = null;
        }
        else
        {
            Status = "NeedsFix";
            NeedsFixBy = score < 50 ? "PM" : "Coder";
        }

        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkReadyForNextPhase()
    {
        if (Status != "QaPassed")
            throw new InvalidOperationException(
                $"Phase cannot advance from status '{Status}'. Required: QaPassed.");

        Status = "Completed";
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkFixDoneByCoder(string summary)
    {
        if (Status is not ("NeedsCoderFix" or "NeedsFix"))
            throw new InvalidOperationException(
                $"Coder fix cannot be marked done from status '{Status}'. Allowed: NeedsCoderFix, NeedsFix.");

        CoderBuildSummary = summary.Trim();
        CoderBuildPassed = true;
        Status = "Built";
        NeedsFixBy = null;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkFixDoneByPm(string updatedPlan)
    {
        if (Status != "NeedsFix")
            throw new InvalidOperationException(
                $"PM fix cannot be marked done from status '{Status}'. Required: NeedsFix.");

        PmPlan = updatedPlan.Trim();
        Status = "Built";
        NeedsFixBy = null;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
