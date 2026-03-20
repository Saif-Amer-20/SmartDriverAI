using System.Text.Json;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Persistence;

public sealed class JsonSettingsStore : ISettingsStore
{
    private readonly string _settingsPath;

    public JsonSettingsStore(string rootPath)
    {
        Directory.CreateDirectory(rootPath);
        _settingsPath = Path.Combine(rootPath, "providers.settings.json");
    }

    public async Task<ProviderSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsPath))
            return new ProviderSettings();

        await using var stream = File.OpenRead(_settingsPath);
        var settings = await JsonSerializer.DeserializeAsync<ProviderSettings>(stream, cancellationToken: cancellationToken);
        return settings ?? new ProviderSettings();
    }

    public async Task SaveAsync(ProviderSettings settings, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);
        await using var stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, new JsonSerializerOptions { WriteIndented = true }, cancellationToken);
    }
}
