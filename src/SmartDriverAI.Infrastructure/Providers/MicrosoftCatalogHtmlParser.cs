using System.Globalization;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Helpers;

namespace SmartDriverAI.Infrastructure.Providers;

public sealed class MicrosoftCatalogHtmlParser
{
    private static readonly Regex DirectLinkRegex = new(
        @"https:\/\/(?:catalog\.s\.download|download)\.windowsupdate\.com\/[^'""<\s\\]+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex GuidRegex = new(
        @"\b[0-9a-fA-F]{8}\-(?:[0-9a-fA-F]{4}\-){3}[0-9a-fA-F]{12}\b",
        RegexOptions.Compiled);

    private static readonly Regex TitleRegex = new(
        @"ScopedViewHandler_labelTitle_(?<i>\d+)[^>]*>(?<v>.*?)<",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex ProductsRegex = new(
        @"ScopedViewHandler_labelProducts_(?<i>\d+)[^>]*>(?<v>.*?)<",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex VersionRegex = new(
        @"ScopedViewHandler_labelVersion_(?<i>\d+)[^>]*>(?<v>.*?)<",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex SizeRegex = new(
        @"ScopedViewHandler_labelSize_(?<i>\d+)[^>]*>(?<v>.*?)<",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex DateRegex = new(
        @"ScopedViewHandler_labelLastUpdated_(?<i>\d+)[^>]*>(?<v>.*?)<",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    public IReadOnlyList<DriverCandidate> ParseSearchResults(string html, string query, string searchUrl)
    {
        var titles = ExtractIndexedValues(TitleRegex, html);
        var products = ExtractIndexedValues(ProductsRegex, html);
        var versions = ExtractIndexedValues(VersionRegex, html);
        var sizes = ExtractIndexedValues(SizeRegex, html);
        var dates = ExtractIndexedValues(DateRegex, html);
        var ids = GuidRegex.Matches(html).Select(m => m.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        // Debug: Save search results HTML
        var debugPath = Path.Combine(Path.GetTempPath(), $"catalog_search_{query.Replace("\\", "_").Replace("/", "_").Replace(":", "_")}.html");
        try { File.WriteAllText(debugPath, html); } catch { /* Ignore */ }

        if (ids.Count == 0)
        {
            System.Diagnostics.Debug.WriteLine($"Warning: No GUIDs found in search results for '{query}'. HTML saved to {debugPath}");
        }

        var count = Math.Max(ids.Count, titles.Count);
        var list = new List<DriverCandidate>();

        for (var i = 0; i < count; i++)
        {
            var packageName = titles.TryGetValue(i, out var title)
                ? title
                : $"Microsoft Catalog result {i + 1} for {query}";

            var updateId = i < ids.Count ? ids[i] : null;

            // Skip entries without valid update IDs
            if (string.IsNullOrWhiteSpace(updateId))
            {
                System.Diagnostics.Debug.WriteLine($"Skipping entry '{packageName}' - no update ID found");
                continue;
            }

            var candidate = new DriverCandidate
            {
                ProviderName = "MicrosoftCatalog",
                PackageName = packageName,
                Version = versions.TryGetValue(i, out var version) ? version : "0.0.0.0",
                Product = products.TryGetValue(i, out var product) ? product : null,
                SearchUrl = searchUrl,
                CatalogUpdateId = updateId,
                DownloadFileName = null,
                PackageType = PackageType.Unknown,
                Publisher = "Microsoft Windows Hardware Compatibility Publisher",
                IsOfficial = true,
                MatchConfidence = 0.90,
                StabilityScore = 0.92,
                ReleaseDate = dates.TryGetValue(i, out var date) && DateTimeOffset.TryParse(date, out var parsedDate) ? parsedDate : null,
                SizeBytes = sizes.TryGetValue(i, out var sizeText) ? ParseSizeToBytes(sizeText) : null
            };

            list.Add(candidate);
        }

        if (list.Count == 0)
        {
            System.Diagnostics.Debug.WriteLine($"No valid candidates found for query '{query}'");
            list.Add(new DriverCandidate
            {
                ProviderName = "MicrosoftCatalog",
                PackageName = $"No downloadable results for {query}",
                Publisher = "Microsoft Windows Hardware Compatibility Publisher",
                SearchUrl = searchUrl,
                IsOfficial = true,
                MatchConfidence = 0.75,
                StabilityScore = 0.85,
                RiskNotes = "Search page parsed, but no update IDs could be extracted. The catalog structure may have changed."
            });
        }

        return list;
    }

    public IReadOnlyList<ResolvedDownload> ParseDownloadDialog(string html, string updateId, string? sourcePageUrl = null)
    {
        var links = DirectLinkRegex.Matches(html)
            .Select(x => WebUtility.HtmlDecode(x.Value).Replace("\\/", "/"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return links.Select(url =>
        {
            var fileName = Path.GetFileName(new Uri(url).LocalPath);
            return new ResolvedDownload
            {
                UpdateId = updateId,
                Url = url,
                FileName = fileName,
                PackageType = PackageTypeDetector.DetectFromPathOrUrl(fileName),
                SourcePageUrl = sourcePageUrl
            };
        }).ToList();
    }

    private static Dictionary<int, string> ExtractIndexedValues(Regex regex, string html)
    {
        return regex.Matches(html)
            .Select(m => new
            {
                Index = int.TryParse(m.Groups["i"].Value, out var i) ? i : -1,
                Value = CleanupHtml(m.Groups["v"].Value)
            })
            .Where(x => x.Index >= 0 && !string.IsNullOrWhiteSpace(x.Value))
            .GroupBy(x => x.Index)
            .ToDictionary(g => g.Key, g => g.First().Value);
    }

    private static string CleanupHtml(string value)
    {
        var withoutTags = Regex.Replace(value, "<.*?>", string.Empty, RegexOptions.Singleline);
        return WebUtility.HtmlDecode(withoutTags).Trim();
    }

    private static long? ParseSizeToBytes(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var match = Regex.Match(value, @"(?<n>[\d\.,]+)\s*(?<u>KB|MB|GB|B)", RegexOptions.IgnoreCase);
        if (!match.Success)
            return null;

        var numberText = match.Groups["n"].Value.Replace(",", string.Empty);
        if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return null;

        var unit = match.Groups["u"].Value.ToUpperInvariant();
        var multiplier = unit switch
        {
            "KB" => 1024d,
            "MB" => 1024d * 1024d,
            "GB" => 1024d * 1024d * 1024d,
            _ => 1d
        };

        return (long)(number * multiplier);
    }
}
