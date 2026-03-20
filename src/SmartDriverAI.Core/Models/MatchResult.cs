namespace SmartDriverAI.Core.Models;

public sealed class MatchResult
{
    public bool IsMatch { get; init; }
    public double Confidence { get; init; }
    public string? MatchedId { get; init; }
    public string Specificity { get; init; } = "None";
}
