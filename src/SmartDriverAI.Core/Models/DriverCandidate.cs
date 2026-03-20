using SmartDriverAI.Core.Enums;

namespace SmartDriverAI.Core.Models;

public sealed class DriverCandidate
{
    public string ProviderName { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;

    public string? CatalogUpdateId { get; set; }
    public string? SearchUrl { get; set; }
    public string? DownloadUrl { get; set; }
    public string? DownloadFileName { get; set; }
    public string? PackagePath { get; set; }
    public string? ExtractedPath { get; set; }
    public string? InfPath { get; set; }

    public PackageType PackageType { get; set; } = PackageType.Unknown;
    public DateTimeOffset? ReleaseDate { get; set; }
    public long? SizeBytes { get; set; }
    public string? Product { get; set; }
    public string? SilentInstallHint { get; set; }
    public string? RiskNotes { get; set; }

    public double MatchConfidence { get; set; }
    public double VersionScore { get; set; }
    public double StabilityScore { get; set; }
    public double FeedbackScore { get; set; }
    public double RankScore { get; set; }
    public bool IsOfficial { get; set; }

    public SignatureDetails? Signature { get; set; }

    // Match reasoning
    public string? MatchReason { get; set; }
    public List<string> MatchReasons { get; set; } = new();

    // Display properties
    public string DisplayName => $"{PackageName} (v{Version})";
    public string ConfidencePercent => $"{MatchConfidence * 100:F0}%";
    public string RankScorePercent => $"{RankScore * 100:F0}%";
    public string OfficialBadge => IsOfficial ? "🏅 Official" : "Third-party";
    public string SizeDisplay => SizeBytes.HasValue ? $"{SizeBytes.Value / 1024.0 / 1024.0:F1} MB" : "Unknown";
}
