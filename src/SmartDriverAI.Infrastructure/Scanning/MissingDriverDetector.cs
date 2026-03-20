using System.Management;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Scanning;

/// <summary>
/// Detects devices with missing, outdated, or problematic drivers
/// </summary>
public sealed class MissingDriverDetector
{
    public async Task<IReadOnlyList<DeviceInfo>> DetectDevicesNeedingDriversAsync(
        IReadOnlyList<DeviceInfo> allDevices,
        CancellationToken cancellationToken = default)
    {
        var devicesNeedingDrivers = new List<DeviceInfo>();

        await Task.Run(() =>
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_PnPEntity WHERE (ConfigManagerErrorCode <> 0) OR (Status <> 'OK')");

            var problematicDeviceIds = new Dictionary<string, (uint ErrorCode, string Status)>(StringComparer.OrdinalIgnoreCase);

            foreach (ManagementObject obj in searcher.Get())
            {
                var deviceId = obj["PNPDeviceID"]?.ToString();
                if (!string.IsNullOrWhiteSpace(deviceId))
                {
                    var errorCode = obj["ConfigManagerErrorCode"] != null ? Convert.ToUInt32(obj["ConfigManagerErrorCode"]) : 0u;
                    var status = obj["Status"]?.ToString() ?? "Unknown";
                    problematicDeviceIds[deviceId] = (errorCode, status);
                }
            }

            // Filter devices that have problems and enrich with status info
            foreach (var device in allDevices)
            {
                if (problematicDeviceIds.TryGetValue(device.InstanceId, out var info))
                {
                    device.HasProblem = true;
                    device.DriverStatus = GetDriverStatusDescription(info.ErrorCode);

                    // Try to get driver details
                    EnrichDriverDetails(device);

                    devicesNeedingDrivers.Add(device);
                }
            }

        }, cancellationToken);

        return devicesNeedingDrivers;
    }

    private void EnrichDriverDetails(DeviceInfo device)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                $"SELECT * FROM Win32_PnPSignedDriver WHERE DeviceID = '{EscapeWmiString(device.InstanceId)}'");

            var driver = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
            if (driver != null)
            {
                device.DriverVersion = driver["DriverVersion"]?.ToString();
                device.DriverProvider = driver["DriverProviderName"]?.ToString();
            }
        }
        catch
        {
            // Ignore errors
        }
    }

    private static string GetDriverStatusDescription(uint errorCode)
    {
        return errorCode switch
        {
            0 => "OK",
            1 => "Not Configured",
            10 => "Driver Not Started",
            18 => "Needs Reinstall",
            28 => "Driver Not Installed",
            31 => "Driver Not Working",
            _ => $"Error Code {errorCode}"
        };
    }

    public DeviceDriverStatus GetDriverStatus(string instanceId)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                $"SELECT * FROM Win32_PnPEntity WHERE PNPDeviceID = '{EscapeWmiString(instanceId)}'");

            var device = searcher.Get().Cast<ManagementObject>().FirstOrDefault();
            if (device == null)
                return DeviceDriverStatus.Unknown;

            var errorCode = device["ConfigManagerErrorCode"];
            var status = device["Status"]?.ToString();

            if (errorCode != null && Convert.ToUInt32(errorCode) != 0)
            {
                var code = Convert.ToUInt32(errorCode);
                return code switch
                {
                    1 => DeviceDriverStatus.NotConfigured,
                    10 => DeviceDriverStatus.DriverNotStarted,
                    18 => DeviceDriverStatus.NeedsReinstall,
                    28 => DeviceDriverStatus.DriverNotInstalled,
                    31 => DeviceDriverStatus.DriverNotWorking,
                    _ => DeviceDriverStatus.HasProblem
                };
            }

            if (status != "OK")
                return DeviceDriverStatus.HasProblem;

            return DeviceDriverStatus.OK;
        }
        catch
        {
            return DeviceDriverStatus.Unknown;
        }
    }

    private static string EscapeWmiString(string input)
    {
        return input.Replace("\\", "\\\\").Replace("'", "\\'");
    }
}

public enum DeviceDriverStatus
{
    Unknown,
    OK,
    NotConfigured,
    DriverNotStarted,
    NeedsReinstall,
    DriverNotInstalled,
    DriverNotWorking,
    HasProblem
}
