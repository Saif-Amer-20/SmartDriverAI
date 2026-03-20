namespace SmartDriverAI.Core.Models;

public sealed class FeedbackRecord
{
    public string PackageKey { get; set; } = string.Empty;
    public int SuccessCount { get; set; }
    public int FailureCount { get; set; }
    public double AverageRiskPenalty { get; set; }

    public double Score => (SuccessCount + FailureCount) == 0
        ? 0.5
        : Math.Clamp((double)SuccessCount / (SuccessCount + FailureCount) - AverageRiskPenalty, 0.0, 1.0);
}
