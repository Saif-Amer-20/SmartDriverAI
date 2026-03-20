using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Workflow;

public sealed class DriverRankingService
{
    public void Rank(IList<DriverCandidate> candidates, DriverSelectionMode mode)
    {
        foreach (var c in candidates)
        {
            var officialBoost = c.IsOfficial ? 0.15 : (mode == DriverSelectionMode.Safe ? -0.25 : -0.05);
            var signatureBoost = c.Signature?.IsValid == true ? 0.1 : -0.15;
            var publisherBoost = IsTrustedPublisher(c.Publisher) ? 0.08 : -0.08;
            c.RankScore = c.MatchConfidence * 0.35 + c.StabilityScore * 0.2 + c.FeedbackScore * 0.15 + c.VersionScore * 0.12 + officialBoost + signatureBoost + publisherBoost;
        }
    }

    private static bool IsTrustedPublisher(string publisher)
        => publisher.Contains("Intel", StringComparison.OrdinalIgnoreCase)
        || publisher.Contains("AMD", StringComparison.OrdinalIgnoreCase)
        || publisher.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase)
        || publisher.Contains("Realtek", StringComparison.OrdinalIgnoreCase)
        || publisher.Contains("Microsoft", StringComparison.OrdinalIgnoreCase)
        || publisher.Contains("Gigabyte", StringComparison.OrdinalIgnoreCase);
}
