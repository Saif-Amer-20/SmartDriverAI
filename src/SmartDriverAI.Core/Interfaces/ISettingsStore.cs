using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Core.Interfaces;

public interface ISettingsStore
{
    Task<ProviderSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ProviderSettings settings, CancellationToken cancellationToken = default);
}
