namespace SmartDriverAI;

/// <summary>
/// Helper to get appropriate icons for different device types
/// </summary>
public static class DeviceIconHelper
{
    public static string GetDeviceIcon(string deviceType, string deviceClass)
    {
        // Check class first
        if (!string.IsNullOrWhiteSpace(deviceClass))
        {
            return deviceClass.ToLower() switch
            {
                "display" or "monitor" => "🖥️",
                "net" or "network" => "🌐",
                "audioendpoint" or "media" or "sound" => "🔊",
                "usb" => "🔌",
                "diskdrive" or "hdc" => "💾",
                "keyboard" => "⌨️",
                "mouse" => "🖱️",
                "printer" => "🖨️",
                "bluetooth" => "📶",
                "camera" => "📷",
                "battery" => "🔋",
                "softwarecomponent" => "⚙️",
                "system" => "🖲️",
                _ => GetIconByType(deviceType)
            };
        }

        return GetIconByType(deviceType);
    }

    private static string GetIconByType(string deviceType)
    {
        if (string.IsNullOrWhiteSpace(deviceType))
            return "❓";

        var type = deviceType.ToLower();
        
        if (type.Contains("display") || type.Contains("video") || type.Contains("graphics"))
            return "🖥️";
        
        if (type.Contains("audio") || type.Contains("sound"))
            return "🔊";
        
        if (type.Contains("network") || type.Contains("ethernet") || type.Contains("wifi"))
            return "🌐";
        
        if (type.Contains("usb"))
            return "🔌";
        
        if (type.Contains("disk") || type.Contains("storage"))
            return "💾";
        
        if (type.Contains("bluetooth"))
            return "📶";
        
        if (type.Contains("camera"))
            return "📷";
        
        if (type.Contains("system"))
            return "⚙️";
        
        if (type.Contains("processor") || type.Contains("cpu"))
            return "🔧";

        return "🔷"; // Generic device
    }

    public static string GetDeviceTypeArabic(string deviceType, string deviceClass)
    {
        if (!string.IsNullOrWhiteSpace(deviceClass))
        {
            var arabic = deviceClass.ToLower() switch
            {
                "display" or "monitor" => "شاشة عرض",
                "net" or "network" => "بطاقة شبكة",
                "audioendpoint" or "media" or "sound" => "بطاقة صوت",
                "usb" => "جهاز USB",
                "diskdrive" or "hdc" => "قرص تخزين",
                "keyboard" => "لوحة مفاتيح",
                "mouse" => "فأرة",
                "printer" => "طابعة",
                "bluetooth" => "بلوتوث",
                "camera" => "كاميرا",
                "battery" => "بطارية",
                "softwarecomponent" => "مكون برمجي",
                "system" => "مكون نظام",
                _ => GetArabicByType(deviceType)
            };

            if (!string.IsNullOrEmpty(arabic))
                return arabic;
        }

        return GetArabicByType(deviceType);
    }

    private static string GetArabicByType(string deviceType)
    {
        if (string.IsNullOrWhiteSpace(deviceType))
            return "جهاز غير معروف";

        var type = deviceType.ToLower();
        
        if (type.Contains("display") || type.Contains("video") || type.Contains("graphics"))
            return "بطاقة رسومات";
        
        if (type.Contains("audio") || type.Contains("sound"))
            return "بطاقة صوت";
        
        if (type.Contains("network") || type.Contains("ethernet"))
            return "بطاقة شبكة";
        
        if (type.Contains("wifi"))
            return "واي فاي";
        
        if (type.Contains("usb"))
            return "جهاز USB";
        
        if (type.Contains("disk") || type.Contains("storage"))
            return "قرص تخزين";
        
        if (type.Contains("bluetooth"))
            return "بلوتوث";
        
        if (type.Contains("camera"))
            return "كاميرا";
        
        if (type.Contains("system"))
            return "مكون نظام";

        return deviceType;
    }

    public static string GetProblemExplanation(string driverStatus, bool hasProblem)
    {
        if (!hasProblem)
            return "✅ Driver working correctly";

        return driverStatus switch
        {
            "Driver Not Installed" => "❌ Driver not installed - Device will not function properly until correct driver is installed",
            "Needs Reinstall" => "🔄 Needs reinstallation - Current driver is corrupted or outdated",
            "Driver Not Working" => "⚠️ Driver not functioning - May be incompatible with Windows or hardware",
            "Driver Not Started" => "⏸️ Driver not started - Problem with automatic startup",
            "Not Configured" => "⚙️ Not configured - Requires manual setup or new driver",
            _ => $"⚠️ Driver problem: {driverStatus}"
        };
    }

    /// <summary>
    /// Get detailed explanation of what the device does and why driver is needed
    /// </summary>
    public static string GetDevicePurpose(string deviceClass, string deviceType)
    {
        if (!string.IsNullOrWhiteSpace(deviceClass))
        {
            var purpose = deviceClass.ToLower() switch
            {
                "display" or "monitor" => "Controls display output to your screen - ensures optimal resolution and color quality",
                "net" or "network" => "Manages network connectivity - required for internet access and local network communication",
                "audioendpoint" or "media" or "sound" => "Controls audio output and input - handles all sound through speakers and microphone",
                "softwarecomponent" => "Software support component - enhances system stability and enables specific hardware features",
                "system" => "Core system component on the motherboard - critical for proper hardware communication",
                "usb" => "Manages USB ports and devices - required for external peripherals to function properly",
                "bluetooth" => "Enables Bluetooth wireless connectivity - allows pairing with wireless devices",
                _ => "System component - driver ensures proper functionality and optimal performance"
            };

            if (!string.IsNullOrEmpty(purpose))
                return purpose;
        }

        return "System component - driver ensures optimal performance and Windows compatibility";
    }
}
