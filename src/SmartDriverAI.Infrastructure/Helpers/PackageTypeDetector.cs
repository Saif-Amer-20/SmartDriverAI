using SmartDriverAI.Core.Enums;

namespace SmartDriverAI.Infrastructure.Helpers;

public static class PackageTypeDetector
{
    public static PackageType DetectFromPathOrUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return PackageType.Unknown;

        var clean = value.Split('?', '#')[0];
        var ext = Path.GetExtension(clean).ToLowerInvariant();

        return ext switch
        {
            ".inf" => PackageType.Inf,
            ".cab" => PackageType.Cab,
            ".zip" => PackageType.Zip,
            ".msi" => PackageType.Msi,
            ".exe" => PackageType.Exe,
            ".msu" => PackageType.Msu,
            _ => PackageType.Unknown
        };
    }
}
