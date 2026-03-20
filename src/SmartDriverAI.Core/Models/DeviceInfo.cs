namespace SmartDriverAI.Core.Models;

public sealed class DeviceInfo
{
    public string InstanceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Class { get; set; }
    public string VendorId { get; set; } = string.Empty;
    public string DeviceType { get; set; } = string.Empty;
    public List<string> HardwareIds { get; set; } = new();
    public List<string> CompatibleIds { get; set; } = new();

    // Driver status information
    public string? DriverStatus { get; set; }
    public string? DriverVersion { get; set; }
    public string? DriverProvider { get; set; }
    public bool HasProblem { get; set; }

    // Display properties - will be set by helper
    public string DeviceIcon { get; set; } = "🔷";
    public string DeviceTypeArabic { get; set; } = "جهاز";
    public string ProblemExplanation { get; set; } = string.Empty;
    public string DevicePurpose { get; set; } = string.Empty;

    public string DisplayName => string.IsNullOrWhiteSpace(Name) || Name == "Unknown" ? "جهاز غير معروف" : Name;
    public string StatusIcon => HasProblem ? "⚠️" : "✓";
    public string ShortHardwareId => HardwareIds.FirstOrDefault() ?? "N/A";
    public string VendorName => GetVendorName(VendorId);

    private static string GetVendorName(string vendorId)
    {
        if (string.IsNullOrWhiteSpace(vendorId))
            return string.Empty;

        return vendorId.ToUpper() switch
        {
            "8086" => "Intel",
            "1022" => "AMD",
            "10DE" => "NVIDIA",
            "1002" => "AMD/ATI",
            "14E4" => "Broadcom",
            "168C" => "Qualcomm Atheros",
            "8087" => "Intel",
            "1414" => "Microsoft",
            _ => vendorId
        };
    }
}
