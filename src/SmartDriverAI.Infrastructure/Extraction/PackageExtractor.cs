using System.IO.Compression;
using SmartDriverAI.Core.Enums;
using SmartDriverAI.Infrastructure.Helpers;
using SmartDriverAI.Infrastructure.Installation;

namespace SmartDriverAI.Infrastructure.Extraction;

public sealed class PackageExtractor
{
    private readonly ProcessRunner _runner;

    public PackageExtractor(ProcessRunner? runner = null)
    {
        _runner = runner ?? new ProcessRunner();
    }

    public async Task<string> ExtractAsync(string packagePath, string outputRoot, CancellationToken cancellationToken = default)
    {
        var outDir = Path.Combine(outputRoot, Path.GetFileNameWithoutExtension(packagePath));
        Directory.CreateDirectory(outDir);

        var ext = PackageTypeDetector.DetectFromPathOrUrl(packagePath);
        switch (ext)
        {
            case PackageType.Zip:
                ZipFile.ExtractToDirectory(packagePath, outDir, overwriteFiles: true);
                break;

            case PackageType.Cab:
                await _runner.RunAsync("expand", $"\"{packagePath}\" -F:* \"{outDir}\"", outDir, cancellationToken);
                break;

            case PackageType.Msu:
                await _runner.RunAsync("expand", $"\"{packagePath}\" -F:* \"{outDir}\"", outDir, cancellationToken);
                break;

            case PackageType.Msi:
                await _runner.RunAsync("msiexec", $"/a \"{packagePath}\" /qn TARGETDIR=\"{outDir}\"", outDir, cancellationToken);
                break;

            case PackageType.Exe:
                await TryExtractExecutableAsync(packagePath, outDir, cancellationToken);
                break;

            default:
                File.Copy(packagePath, Path.Combine(outDir, Path.GetFileName(packagePath)), true);
                break;
        }

        return outDir;
    }

    private async Task TryExtractExecutableAsync(string packagePath, string outDir, CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(packagePath).ToLowerInvariant();
        var attempts = new List<(string Args, double Confidence)>
        {
            ($"/extract:\"{outDir}\" /quiet", 0.75),
            ($"-extract \"{outDir}\" -s", 0.70),
            ($"/s /e /f \"{outDir}\"", 0.55),
            ($"/a /s /v\"/qn TARGETDIR={outDir}\"", 0.40),
        };

        if (fileName.Contains("nvidia"))
            attempts.Insert(0, ($"-s -extractonly=\"{outDir}\"", 0.80));

        foreach (var attempt in attempts.OrderByDescending(x => x.Confidence))
        {
            var result = await _runner.RunAsync(packagePath, attempt.Args, Path.GetDirectoryName(packagePath), cancellationToken);
            if (result.IsSuccess && Directory.EnumerateFiles(outDir, "*", SearchOption.AllDirectories).Any())
                return;
        }

        // Fallback so downstream logic can still inspect the original file.
        File.Copy(packagePath, Path.Combine(outDir, Path.GetFileName(packagePath)), true);
    }
}
