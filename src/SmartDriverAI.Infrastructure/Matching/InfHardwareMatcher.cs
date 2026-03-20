using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Matching;

public sealed class InfHardwareMatcher
{
    public MatchResult Match(DeviceInfo device, string infContent)
    {
        foreach (var id in device.HardwareIds.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (ContainsId(infContent, id))
                return new MatchResult { IsMatch = true, Confidence = 1.0, MatchedId = id, Specificity = "ExactHardwareId" };
        }

        foreach (var id in device.CompatibleIds.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (ContainsId(infContent, id))
                return new MatchResult { IsMatch = true, Confidence = 0.75, MatchedId = id, Specificity = "CompatibleId" };
        }

        var broad = device.HardwareIds.Concat(device.CompatibleIds)
            .Select(GetBroadPrefix)
            .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));

        if (!string.IsNullOrWhiteSpace(broad) && infContent.Contains(broad, StringComparison.OrdinalIgnoreCase))
            return new MatchResult { IsMatch = true, Confidence = 0.4, MatchedId = broad, Specificity = "BroadVendorMatch" };

        return new MatchResult { IsMatch = false, Confidence = 0.0 };
    }

    private static bool ContainsId(string content, string id) =>
        content.Contains(id, StringComparison.OrdinalIgnoreCase);

    private static string GetBroadPrefix(string id)
    {
        var ven = IndexToken(id, "VEN_");
        var dev = IndexToken(id, "DEV_");
        return string.IsNullOrWhiteSpace(ven) ? string.Empty : $"VEN_{ven}" + (string.IsNullOrWhiteSpace(dev) ? string.Empty : $"&DEV_{dev}");
    }

    private static string IndexToken(string input, string token)
    {
        var idx = input.IndexOf(token, StringComparison.OrdinalIgnoreCase);
        return idx >= 0 && input.Length >= idx + token.Length + 4 ? input.Substring(idx + token.Length, 4) : string.Empty;
    }
}
