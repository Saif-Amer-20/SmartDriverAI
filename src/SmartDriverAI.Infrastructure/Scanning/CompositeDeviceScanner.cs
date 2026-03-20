using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Scanning;

public sealed class CompositeDeviceScanner : IDeviceScanner
{
    private readonly IReadOnlyList<IDeviceScanner> _scanners;

    public CompositeDeviceScanner(params IDeviceScanner[] scanners) => _scanners = scanners;

    public async Task<IReadOnlyList<DeviceInfo>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var map = new Dictionary<string, DeviceInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var scanner in _scanners)
        {
            foreach (var d in await scanner.ScanAsync(cancellationToken))
            {
                var key = string.IsNullOrWhiteSpace(d.InstanceId) ? d.Name : d.InstanceId;
                if (!map.TryGetValue(key, out var existing))
                {
                    map[key] = d;
                    continue;
                }
                existing.Name = string.IsNullOrWhiteSpace(existing.Name) ? d.Name : existing.Name;
                existing.DeviceType = string.IsNullOrWhiteSpace(existing.DeviceType) ? d.DeviceType : existing.DeviceType;
                existing.HardwareIds = existing.HardwareIds.Union(d.HardwareIds, StringComparer.OrdinalIgnoreCase).ToList();
                existing.CompatibleIds = existing.CompatibleIds.Union(d.CompatibleIds, StringComparer.OrdinalIgnoreCase).ToList();
            }
        }
        return map.Values.ToList();
    }
}
