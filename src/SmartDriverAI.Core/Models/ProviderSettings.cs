namespace SmartDriverAI.Core.Models;

public sealed class ProviderSettings
{
    public bool EnableMicrosoftCatalog { get; set; } = true;
    public bool EnableIntel { get; set; } = true;
    public bool EnableAmd { get; set; } = true;
    public bool EnableGigabyte { get; set; } = true;
    public bool OfficialOnlyInSafeMode { get; set; } = true;
    public string WorkspacePath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartDriverAI");
}
