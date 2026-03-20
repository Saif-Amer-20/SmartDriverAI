using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Providers;

public sealed class SampleOfficialProvider : IDriverProvider
{
    public Task<IReadOnlyList<DriverCandidate>> SearchAsync(DeviceInfo device, CancellationToken cancellationToken = default)
    {
        var key = device.HardwareIds.FirstOrDefault() ?? device.InstanceId;
        IReadOnlyList<DriverCandidate> result = new[]
        {
            new DriverCandidate
            {
                ProviderName = "OfficialSample",
                PackageName = $"Driver for {device.Name}",
                Version = "1.0.0.0",
                Publisher = "Intel Corporation",
                IsOfficial = true,
                MatchConfidence = 0.9,
                StabilityScore = 0.85,
                FeedbackScore = 0.6,
                DownloadUrl = $"https://example.invalid/drivers?q={Uri.EscapeDataString(key)}",
                PackageType = PackageType.Exe,
                SilentInstallHint = "Vendor EXE"
            }
        };
        return Task.FromResult(result);
    }
}
