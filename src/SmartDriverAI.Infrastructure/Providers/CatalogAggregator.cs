using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Providers;

public sealed class CatalogAggregator
{
    private readonly IEnumerable<IDriverProvider> _providers;

    public CatalogAggregator(IEnumerable<IDriverProvider> providers)
    {
        _providers = providers;
    }

    public async Task<IReadOnlyList<DriverCandidate>> SearchAsync(DeviceInfo device, ProviderSettings settings, DriverSelectionMode mode, CancellationToken cancellationToken = default)
    {
        var enabledProviders = _providers.Where(p => IsEnabled(p, settings)).ToList();
        var results = new List<DriverCandidate>();

        foreach (var provider in enabledProviders)
        {
            var candidates = await provider.SearchAsync(device, cancellationToken);
            if (mode == DriverSelectionMode.Safe && settings.OfficialOnlyInSafeMode)
                candidates = candidates.Where(x => x.IsOfficial).ToList();

            results.AddRange(candidates);
        }

        return results;
    }

    private static bool IsEnabled(IDriverProvider provider, ProviderSettings settings)
    {
        var name = provider.GetType().Name.ToLowerInvariant();
        if (name.Contains("microsoft")) return settings.EnableMicrosoftCatalog;
        if (name.Contains("intel")) return settings.EnableIntel;
        if (name.Contains("amd")) return settings.EnableAmd;
        if (name.Contains("gigabyte")) return settings.EnableGigabyte;
        return true;
    }
}
