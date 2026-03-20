using SmartDriverAI.Core.Enums;

namespace SmartDriverAI.Core.Models;

public sealed class ResolvedDownload
{
    public string UpdateId { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public PackageType PackageType { get; set; } = PackageType.Unknown;
    public string? SourcePageUrl { get; set; }
    public string? Notes { get; set; }
}
