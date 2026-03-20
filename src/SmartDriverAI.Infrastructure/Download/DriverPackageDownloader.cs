using System.Net;
using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Helpers;

namespace SmartDriverAI.Infrastructure.Download;

public sealed class DriverPackageDownloader
{
    private readonly HttpClient _http;

    public DriverPackageDownloader(HttpClient? httpClient = null)
    {
        _http = httpClient ?? CreateClient();
    }

    public async Task<string> DownloadAsync(
        DriverCandidate candidate,
        string downloadRoot,
        IProgress<WorkflowProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(candidate.DownloadUrl))
            throw new InvalidOperationException("Candidate has no direct download URL.");

        Directory.CreateDirectory(downloadRoot);

        using var response = await _http.GetAsync(candidate.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        var totalBytes = response.Content.Headers.ContentLength;
        var fileName = ResolveFileName(candidate, response);
        var destinationPath = Path.Combine(downloadRoot, fileName);

        if (File.Exists(destinationPath) && totalBytes.HasValue && new FileInfo(destinationPath).Length == totalBytes.Value)
        {
            candidate.PackagePath = destinationPath;
            candidate.PackageType = PackageTypeDetector.DetectFromPathOrUrl(destinationPath);
            return destinationPath;
        }

        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var output = File.Create(destinationPath);

        var buffer = new byte[1024 * 128];
        long bytesReadTotal = 0;
        while (true)
        {
            var bytesRead = await input.ReadAsync(buffer, cancellationToken);
            if (bytesRead == 0)
                break;

            await output.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
            bytesReadTotal += bytesRead;

            if (totalBytes.HasValue && totalBytes.Value > 0)
            {
                var percent = (int)Math.Clamp((bytesReadTotal * 100d) / totalBytes.Value, 0, 100);
                progress?.Report(new WorkflowProgress
                {
                    Percent = percent,
                    Stage = "Download",
                    Message = $"{fileName} ({bytesReadTotal / 1024d / 1024d:0.0} MB / {totalBytes.Value / 1024d / 1024d:0.0} MB)"
                });
            }
        }

        candidate.PackagePath = destinationPath;
        candidate.DownloadFileName = fileName;
        candidate.PackageType = PackageTypeDetector.DetectFromPathOrUrl(destinationPath);
        return destinationPath;
    }

    private static string ResolveFileName(DriverCandidate candidate, HttpResponseMessage response)
    {
        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName
            ?? candidate.DownloadFileName;

        if (!string.IsNullOrWhiteSpace(fileName))
            return Sanitize(Path.GetFileName(fileName.Trim('"')));

        if (!string.IsNullOrWhiteSpace(candidate.DownloadUrl))
        {
            var urlPathName = Path.GetFileName(new Uri(candidate.DownloadUrl).LocalPath);
            if (!string.IsNullOrWhiteSpace(urlPathName))
                return Sanitize(urlPathName);
        }

        return Sanitize($"{candidate.ProviderName}_{candidate.PackageName}".Replace(' ', '_')) + ".bin";
    }

    private static string Sanitize(string fileName)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            fileName = fileName.Replace(c, '_');
        return fileName;
    }

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        };
        var http = new HttpClient(handler);
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SmartDriverAI/14.0");
        http.Timeout = TimeSpan.FromMinutes(30);
        return http;
    }
}
