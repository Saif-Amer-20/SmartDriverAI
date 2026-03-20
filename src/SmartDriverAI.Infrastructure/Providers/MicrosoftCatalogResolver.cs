using System.Net;
using System.Text;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Providers;

public sealed class MicrosoftCatalogResolver
{
    private readonly HttpClient _http;
    private readonly MicrosoftCatalogHtmlParser _parser = new();

    public MicrosoftCatalogResolver(HttpClient? httpClient = null)
    {
        _http = httpClient ?? CreateClient();
    }

    public async Task<IReadOnlyList<DriverCandidate>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var url = $"https://www.catalog.update.microsoft.com/Search.aspx?q={Uri.EscapeDataString(query)}";
        using var response = await _http.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        return _parser.ParseSearchResults(html, query, url);
    }

    public async Task<IReadOnlyList<ResolvedDownload>> ResolveDownloadsAsync(string updateId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(updateId))
            return Array.Empty<ResolvedDownload>();

        var payload = $"[{{\"size\":0,\"languages\":\"\",\"uidInfo\":\"{updateId}\",\"updateID\":\"{updateId}\"}}]";
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["updateIDs"] = payload
        });

        try
        {
            using var response = await _http.PostAsync("https://www.catalog.update.microsoft.com/DownloadDialog.aspx", content, cancellationToken);
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync(cancellationToken);

            // Debug: Save HTML for troubleshooting
            var debugPath = Path.Combine(Path.GetTempPath(), $"catalog_download_{updateId}.html");
            try { await File.WriteAllTextAsync(debugPath, html, cancellationToken); } catch { /* Ignore */ }

            var downloads = _parser.ParseDownloadDialog(html, updateId, "https://www.catalog.update.microsoft.com/DownloadDialog.aspx");
            if (downloads.Count > 0)
                return downloads;

            // Fallback: some pages return escaped script blobs.
            html = WebUtility.HtmlDecode(html);
            downloads = _parser.ParseDownloadDialog(html, updateId, "https://www.catalog.update.microsoft.com/DownloadDialog.aspx");

            if (downloads.Count == 0)
            {
                // Log that we got empty results (HTML saved to debugPath for inspection)
                System.Diagnostics.Debug.WriteLine($"No downloads found for update {updateId}. HTML saved to {debugPath}");
            }

            return downloads;
        }
        catch (HttpRequestException ex)
        {
            System.Diagnostics.Debug.WriteLine($"HTTP error resolving update {updateId}: {ex.Message}");
            throw;
        }
    }

    public async Task<ResolvedDownload?> ResolveBestDownloadAsync(DriverCandidate candidate, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(candidate.DownloadUrl))
        {
            return new ResolvedDownload
            {
                UpdateId = candidate.CatalogUpdateId ?? string.Empty,
                Url = candidate.DownloadUrl!,
                FileName = candidate.DownloadFileName ?? Path.GetFileName(new Uri(candidate.DownloadUrl!).LocalPath),
                PackageType = candidate.PackageType,
                SourcePageUrl = candidate.SearchUrl
            };
        }

        if (string.IsNullOrWhiteSpace(candidate.CatalogUpdateId))
            return null;

        var downloads = await ResolveDownloadsAsync(candidate.CatalogUpdateId, cancellationToken);
        return downloads
            .OrderByDescending(x => x.PackageType == SmartDriverAI.Core.Enums.PackageType.Cab || x.PackageType == SmartDriverAI.Core.Enums.PackageType.Msu)
            .ThenBy(x => x.FileName.Length)
            .FirstOrDefault();
    }

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        };

        var http = new HttpClient(handler);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SmartDriverAI/14.0");
        http.Timeout = TimeSpan.FromMinutes(3);
        http.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        return http;
    }
}
