using System.Management;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Scanning;

public sealed class WmiDeviceScanner : IDeviceScanner
{
    public Task<IReadOnlyList<DeviceInfo>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var result = new List<DeviceInfo>();
        using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity");
        foreach (ManagementObject o in searcher.Get())
        {
            var ids = (o["HardwareID"] as string[])?.ToList() ?? new List<string>();
            var compatible = (o["CompatibleID"] as string[])?.ToList() ?? new List<string>();
            var pnpId = o["PNPDeviceID"]?.ToString() ?? string.Empty;
            result.Add(new DeviceInfo
            {
                InstanceId = pnpId,
                Name = o["Name"]?.ToString() ?? pnpId,
                Class = o["PNPClass"]?.ToString(),
                VendorId = ExtractVendorId(ids.FirstOrDefault() ?? pnpId),
                DeviceType = o["ClassGuid"]?.ToString() ?? o["PNPClass"]?.ToString() ?? "Unknown",
                HardwareIds = ids,
                CompatibleIds = compatible
            });
        }
        return Task.FromResult<IReadOnlyList<DeviceInfo>>(result);
    }

    private static string ExtractVendorId(string input)
    {
        var idx = input.IndexOf("VEN_", StringComparison.OrdinalIgnoreCase);
        return idx >= 0 && input.Length >= idx + 8 ? input.Substring(idx + 4, 4) : string.Empty;
    }
}
