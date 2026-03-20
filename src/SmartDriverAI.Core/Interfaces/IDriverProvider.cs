using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Core.Interfaces;

public interface IDriverProvider
{
    Task<IReadOnlyList<DriverCandidate>> SearchAsync(DeviceInfo device, CancellationToken cancellationToken = default);
}
