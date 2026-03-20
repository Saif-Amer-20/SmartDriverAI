using System.Diagnostics;
using System.Text.Json;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Scanning;

public sealed class PowerShellDeviceScanner : IDeviceScanner
{
    public async Task<IReadOnlyList<DeviceInfo>> ScanAsync(CancellationToken cancellationToken = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "powershell",
            Arguments = "-NoProfile -Command \"Get-PnpDevice | Select-Object FriendlyName,InstanceId,Class | ConvertTo-Json -Depth 3\"",
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var process = Process.Start(psi)!;
        var json = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(json)) return Array.Empty<DeviceInfo>();

        var doc = JsonDocument.Parse(json);
        var items = doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement.EnumerateArray().ToArray()
            : new[] { doc.RootElement };
        var list = new List<DeviceInfo>();
        foreach (var item in items)
        {
            list.Add(new DeviceInfo
            {
                Name = item.TryGetProperty("FriendlyName", out var n) ? n.GetString() ?? string.Empty : string.Empty,
                InstanceId = item.TryGetProperty("InstanceId", out var i) ? i.GetString() ?? string.Empty : string.Empty,
                DeviceType = item.TryGetProperty("Class", out var c) ? c.GetString() ?? "Unknown" : "Unknown"
            });
        }
        return list;
    }
}
