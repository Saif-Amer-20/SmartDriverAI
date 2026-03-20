using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Providers;

public sealed class MicrosoftCatalogProvider : IDriverProvider
{
    private readonly MicrosoftCatalogResolver _resolver;

    public MicrosoftCatalogProvider(MicrosoftCatalogResolver? resolver = null)
    {
        _resolver = resolver ?? new MicrosoftCatalogResolver();
    }

    public async Task<IReadOnlyList<DriverCandidate>> SearchAsync(DeviceInfo device, CancellationToken cancellationToken = default)
    {
        var query = device.HardwareIds.FirstOrDefault()
            ?? device.CompatibleIds.FirstOrDefault()
            ?? device.InstanceId;

        var items = await _resolver.SearchAsync(query, cancellationToken);

        foreach (var item in items)
        {
            item.ProviderName = "MicrosoftCatalog";
            item.Publisher = string.IsNullOrWhiteSpace(item.Publisher)
                ? "Microsoft Windows Hardware Compatibility Publisher"
                : item.Publisher;
            item.IsOfficial = true;
            item.MatchConfidence = Math.Max(item.MatchConfidence, 0.90);
            item.StabilityScore = Math.Max(item.StabilityScore, 0.90);
        }

        return items;
    }
}
