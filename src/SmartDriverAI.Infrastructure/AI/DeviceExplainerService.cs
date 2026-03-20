using SmartDriverAI.Infrastructure.Logging;
using System.Text;

namespace SmartDriverAI.Infrastructure.AI;

public class DeviceExplainerService
{
    private readonly FileLogService _logger;
    private readonly Dictionary<string, string> _cache = new();

    public DeviceExplainerService(FileLogService logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Get intelligent explanation for a device based on its name and type
    /// </summary>
    public async Task<string> GetDeviceExplanationAsync(string deviceName, string deviceType, string deviceClass)
    {
        await Task.CompletedTask; // For async interface consistency

        var cacheKey = $"{deviceName}|{deviceType}|{deviceClass}";

        // Check cache first
        if (_cache.TryGetValue(cacheKey, out var cached))
            return cached;

        // Generate explanation based on device name and type
        var explanation = GenerateSmartExplanation(deviceName, deviceType, deviceClass);

        _cache[cacheKey] = explanation;
        return explanation;
    }

    private string GenerateSmartExplanation(string deviceName, string deviceType, string deviceClass)
    {
        var name = deviceName?.ToLower() ?? "";
        var type = deviceType?.ToLower() ?? "";
        var cls = deviceClass?.ToLower() ?? "";

        // Intel-specific components
        if (name.Contains("xtu") || name.Contains("extreme tuning"))
            return "Intel XTU (Extreme Tuning Utility) component - Enables CPU/GPU overclocking and performance monitoring for advanced users";

        if (name.Contains("intel") && (name.Contains("management engine") || name.Contains("mei") || name.Contains("heci")))
            return "Intel Management Engine Interface - Critical system component for power management, security features, and remote management capabilities";

        if (name.Contains("intel") && name.Contains("serial io"))
            return "Intel Serial IO - Manages touchpad, touchscreen, and sensor devices for better responsiveness and power efficiency";

        if (name.Contains("intel") && (name.Contains("rapid storage") || name.Contains("rst")))
            return "Intel Rapid Storage Technology - Improves SSD/HDD performance and enables RAID configuration";

        if (name.Contains("intel") && name.Contains("chipset"))
            return "Intel Chipset Driver - Essential for motherboard communication between CPU and other components";

        // AMD-specific components
        if (name.Contains("amd") && name.Contains("chipset"))
            return "AMD Chipset Driver - Enables proper communication between AMD CPU and motherboard components";

        if (name.Contains("amd") && (name.Contains("psp") || name.Contains("security processor")))
            return "AMD Platform Security Processor - Handles system security, encryption, and secure boot functionality";

        // Audio devices
        if (name.Contains("audio") || name.Contains("sound") || name.Contains("realtek"))
            return "Audio Controller - Manages sound output to speakers/headphones and input from microphones";

        // Network devices
        if (name.Contains("network") || name.Contains("ethernet") || name.Contains("lan") || name.Contains("realtek") && name.Contains("pcie gbe"))
            return "Ethernet Network Adapter - Provides wired internet connection for faster and more stable network access";

        if (name.Contains("wifi") || name.Contains("wireless") || name.Contains("802.11") || name.Contains("wi-fi"))
            return "Wireless Network Adapter - Enables WiFi connectivity for internet access without cables";

        if (name.Contains("bluetooth"))
            return "Bluetooth Adapter - Enables wireless connection to headphones, mice, keyboards and other Bluetooth devices";

        // Graphics
        if (name.Contains("graphics") || name.Contains("display") || name.Contains("nvidia") || name.Contains("geforce"))
            return "Graphics Processing Unit (GPU) - Handles all visual display, gaming performance, and video rendering";

        if (name.Contains("amd") && (name.Contains("radeon") || name.Contains("graphics")))
            return "AMD Radeon Graphics - Controls display output and gaming performance for AMD graphics cards";

        // USB and peripheral controllers
        if (name.Contains("usb") && (name.Contains("controller") || name.Contains("host") || name.Contains("root hub")))
            return "USB Host Controller - Manages all USB ports and connected devices (mouse, keyboard, external drives, etc.)";

        if (name.Contains("camera") || name.Contains("webcam"))
            return "Integrated Camera - Enables video calls and photo capture functionality";

        if (name.Contains("touchpad") || name.Contains("synaptics") || name.Contains("elan") || name.Contains("precision"))
            return "Touchpad/Precision Touchpad - Laptop pointing device with multi-touch gesture support";

        // Storage controllers
        if (name.Contains("storage") || name.Contains("ahci") || name.Contains("sata") || name.Contains("nvme"))
            return "Storage Controller - Manages hard drives and SSDs, crucial for data read/write performance";

        // Power management
        if (name.Contains("battery") || name.Contains("power") && name.Contains("management"))
            return "Power Management Component - Monitors battery health, charging cycles, and optimizes power consumption";

        if (name.Contains("thermal") || name.Contains("fan"))
            return "Thermal Management - Controls cooling fans and monitors temperatures to prevent overheating";

        // System devices
        if (name.Contains("thunderbolt"))
            return "Thunderbolt Controller - High-speed interface for external displays, storage, and docking stations";

        if (name.Contains("sd") && (name.Contains("card") || name.Contains("reader")))
            return "SD Card Reader - Allows reading memory cards from cameras and other devices";

        // Fallback to class-based detection
        if (!string.IsNullOrEmpty(cls))
        {
            return cls switch
            {
                "softwarecomponent" => "Software Component - Support driver that enhances system stability and enables specific hardware features",
                "system" => "System Device - Core motherboard component essential for hardware communication and system stability",
                "hidclass" => "Human Interface Device - Manages input devices like keyboards, mice, and game controllers",
                "net" => "Network Adapter - Manages network connectivity for internet and local network access",
                "monitor" => "Display Monitor - Controls display output settings and color profiles",
                _ => $"Device Component - System driver that ensures proper hardware functionality and performance"
            };
        }

        return "System Component - Driver ensures optimal performance and compatibility with Windows";
    }

    /// <summary>
    /// Batch explain multiple devices efficiently
    /// </summary>
    public async Task ExplainDevicesAsync(IEnumerable<SmartDriverAI.Core.Models.DeviceInfo> devices)
    {
        var tasks = devices.Select(async device =>
        {
            try
            {
                device.DevicePurpose = await GetDeviceExplanationAsync(
                    device.Name ?? device.DisplayName,
                    device.DeviceType,
                    device.Class ?? ""
                );
            }
            catch (Exception ex)
            {
                await _logger.WriteAsync($"Failed to explain device {device.Name}: {ex.Message}");
                device.DevicePurpose = "مكون من مكونات الجهاز - التعريف يضمن عمله بشكل صحيح";
            }
        });

        await Task.WhenAll(tasks);
    }
}










