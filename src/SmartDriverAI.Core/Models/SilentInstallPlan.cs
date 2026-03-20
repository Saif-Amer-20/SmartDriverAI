using SmartDriverAI.Core.Enums;

namespace SmartDriverAI.Core.Models;

public sealed class SilentInstallPlan
{
    public string StrategyName { get; set; } = string.Empty;
    public PackageType PackageType { get; set; } = PackageType.Unknown;
    public string Executable { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public string? WorkingDirectory { get; set; }
    public double Confidence { get; set; }
    public string? Notes { get; set; }
}
