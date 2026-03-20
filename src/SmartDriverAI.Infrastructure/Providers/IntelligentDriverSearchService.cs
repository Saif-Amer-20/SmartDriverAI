using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Providers;

/// <summary>
/// Intelligent driver search service that tries multiple strategies to find valid download URLs
/// </summary>
public sealed class IntelligentDriverSearchService
{
    private readonly MicrosoftCatalogResolver _catalogResolver;
    private readonly HttpClient _http;

    public IntelligentDriverSearchService(MicrosoftCatalogResolver? catalogResolver = null, HttpClient? httpClient = null)
    {
        _catalogResolver = catalogResolver ?? new MicrosoftCatalogResolver();
        _http = httpClient ?? CreateHttpClient();
    }

    /// <summary>
    /// Intelligently search for drivers using multiple strategies and sources
    /// </summary>
    public async Task<IReadOnlyList<DriverCandidate>> SmartSearchAsync(
        DeviceInfo device, 
        CancellationToken cancellationToken = default)
    {
        var results = new List<DriverCandidate>();

        // Strategy 1: Search by Hardware ID
        foreach (var hwId in device.HardwareIds.Take(3))
        {
            if (string.IsNullOrWhiteSpace(hwId)) continue;
            
            var candidates = await SearchMicrosoftCatalogAsync(hwId, device, cancellationToken);
            results.AddRange(candidates);
        }

        // Strategy 2: Search by Device Name + Vendor
        if (!string.IsNullOrWhiteSpace(device.Name))
        {
            var nameQuery = $"{device.Name} driver";
            var candidates = await SearchMicrosoftCatalogAsync(nameQuery, device, cancellationToken);
            results.AddRange(candidates);
        }

        // Strategy 3: Search by VEN_DEV pattern
        var venDevQuery = ExtractVendorDeviceQuery(device);
        if (!string.IsNullOrWhiteSpace(venDevQuery))
        {
            var candidates = await SearchMicrosoftCatalogAsync(venDevQuery, device, cancellationToken);
            results.AddRange(candidates);
        }

        // Remove duplicates based on CatalogUpdateId
        var unique = results
            .Where(c => !string.IsNullOrWhiteSpace(c.CatalogUpdateId))
            .GroupBy(c => c.CatalogUpdateId)
            .Select(g => g.First())
            .ToList();

        // Enhance results with direct download URLs
        foreach (var candidate in unique)
        {
            await TryResolveDownloadUrlAsync(candidate, cancellationToken);
        }

        return unique;
    }

    private async Task<IReadOnlyList<DriverCandidate>> SearchMicrosoftCatalogAsync(
        string query, 
        DeviceInfo device,
        CancellationToken cancellationToken)
    {
        try
        {
            var results = await _catalogResolver.SearchAsync(query, cancellationToken);
            
            // Filter and score results based on relevance
            foreach (var candidate in results)
            {
                candidate.MatchConfidence = CalculateMatchConfidence(candidate, device);
            }

            return results.Where(c => c.MatchConfidence > 0.3).ToList();
        }
        catch
        {
            return Array.Empty<DriverCandidate>();
        }
    }

    private async Task TryResolveDownloadUrlAsync(DriverCandidate candidate, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(candidate.DownloadUrl))
            return;

        try
        {
            var resolved = await _catalogResolver.ResolveBestDownloadAsync(candidate, cancellationToken);
            if (resolved != null)
            {
                candidate.DownloadUrl = resolved.Url;
                candidate.DownloadFileName = resolved.FileName;
                candidate.PackageType = resolved.PackageType;
            }
        }
        catch
        {
            // Silently fail - candidate will remain without download URL
        }
    }

    private static double CalculateMatchConfidence(DriverCandidate candidate, DeviceInfo device)
    {
        var score = 0.5; // Base score
        var reasons = new List<string>();

        // Check if package name contains device name parts
        if (!string.IsNullOrWhiteSpace(device.Name) && !string.IsNullOrWhiteSpace(candidate.PackageName))
        {
            var deviceWords = device.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var matchedWords = deviceWords.Count(w => 
                candidate.PackageName.Contains(w, StringComparison.OrdinalIgnoreCase));

            if (matchedWords > 0)
            {
                var wordMatchScore = (matchedWords / (double)deviceWords.Length) * 0.3;
                score += wordMatchScore;
                reasons.Add($"✓ Name match: {matchedWords}/{deviceWords.Length} words matched");
            }
        }

        // Check vendor match
        if (!string.IsNullOrWhiteSpace(device.VendorId))
        {
            var vendorNames = new Dictionary<string, string[]>
            {
                ["8086"] = new[] { "Intel", "intel" },
                ["1022"] = new[] { "AMD", "Advanced Micro Devices" },
                ["10DE"] = new[] { "NVIDIA", "nvidia" },
                ["1002"] = new[] { "AMD", "ATI" },
                ["14E4"] = new[] { "Broadcom" },
                ["168C"] = new[] { "Qualcomm", "Atheros" }
            };

            if (vendorNames.TryGetValue(device.VendorId.ToUpper(), out var names))
            {
                if (names.Any(n => candidate.PackageName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
                                   candidate.Publisher.Contains(n, StringComparison.OrdinalIgnoreCase)))
                {
                    score += 0.2;
                    reasons.Add($"✓ Vendor match: {device.VendorId} ({string.Join(", ", names)})");
                }
            }
        }

        // Check if it's official
        if (candidate.IsOfficial)
        {
            reasons.Add("✓ Official driver from Microsoft Catalog");
        }

        // Add hardware ID info if available
        if (device.HardwareIds.Any())
        {
            reasons.Add($"ℹ Device Hardware ID: {device.HardwareIds.First()}");
        }

        candidate.MatchReasons = reasons;
        candidate.MatchReason = reasons.Count > 0 ? string.Join("\n", reasons) : "General compatibility";

        return Math.Clamp(score, 0, 1);
    }

    private static string ExtractVendorDeviceQuery(DeviceInfo device)
    {
        var hwId = device.HardwareIds.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(hwId))
            return string.Empty;

        // Extract VEN_XXXX&DEV_XXXX pattern
        var venIdx = hwId.IndexOf("VEN_", StringComparison.OrdinalIgnoreCase);
        var devIdx = hwId.IndexOf("DEV_", StringComparison.OrdinalIgnoreCase);

        if (venIdx >= 0 && devIdx >= 0)
        {
            var ven = hwId.Substring(venIdx, 8); // VEN_XXXX
            var dev = hwId.Substring(devIdx, 8); // DEV_XXXX
            return $"{ven}&{dev}";
        }

        return string.Empty;
    }

    private static HttpClient CreateHttpClient()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SmartDriverAI/14.0");
        http.Timeout = TimeSpan.FromMinutes(2);
        return http;
    }
}
