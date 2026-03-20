using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Core.Interfaces;

public interface IDeviceScanner
{
    Task<IReadOnlyList<DeviceInfo>> ScanAsync(CancellationToken cancellationToken = default);
}
