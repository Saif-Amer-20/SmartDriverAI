using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Helpers;

namespace SmartDriverAI.Infrastructure.Installation;

public sealed class SilentInstallerPlanner
{
    public IReadOnlyList<SilentInstallPlan> BuildPlans(DriverCandidate candidate)
    {
        var plans = new List<SilentInstallPlan>();

        if (!string.IsNullOrWhiteSpace(candidate.InfPath) && File.Exists(candidate.InfPath))
        {
            plans.Add(new SilentInstallPlan
            {
                StrategyName = "PnPUtil-INF",
                PackageType = PackageType.Inf,
                Executable = "pnputil",
                Arguments = $"/add-driver \"{candidate.InfPath}\" /install",
                WorkingDirectory = Path.GetDirectoryName(candidate.InfPath),
                Confidence = 1.00,
                Notes = "Preferred strategy when an exact or compatible INF was matched."
            });
            return plans;
        }

        var packagePath = candidate.PackagePath;
        if (string.IsNullOrWhiteSpace(packagePath))
            return plans;

        var packageType = candidate.PackageType != PackageType.Unknown
            ? candidate.PackageType
            : PackageTypeDetector.DetectFromPathOrUrl(packagePath);

        switch (packageType)
        {
            case PackageType.Msi:
                plans.Add(new SilentInstallPlan
                {
                    StrategyName = "MSI-Quiet",
                    PackageType = PackageType.Msi,
                    Executable = "msiexec",
                    Arguments = $"/i \"{packagePath}\" /qn /norestart",
                    WorkingDirectory = Path.GetDirectoryName(packagePath),
                    Confidence = 0.95
                });
                break;

            case PackageType.Msu:
                plans.Add(new SilentInstallPlan
                {
                    StrategyName = "WUSA-Quiet",
                    PackageType = PackageType.Msu,
                    Executable = "wusa",
                    Arguments = $"\"{packagePath}\" /quiet /norestart",
                    WorkingDirectory = Path.GetDirectoryName(packagePath),
                    Confidence = 0.92
                });
                break;

            case PackageType.Exe:
                plans.AddRange(BuildExePlans(packagePath, candidate));
                break;

            case PackageType.Inf:
                plans.Add(new SilentInstallPlan
                {
                    StrategyName = "PnPUtil-Package",
                    PackageType = PackageType.Inf,
                    Executable = "pnputil",
                    Arguments = $"/add-driver \"{packagePath}\" /install",
                    WorkingDirectory = Path.GetDirectoryName(packagePath),
                    Confidence = 0.98
                });
                break;
        }

        return plans.OrderByDescending(x => x.Confidence).ToList();
    }

    private static IEnumerable<SilentInstallPlan> BuildExePlans(string packagePath, DriverCandidate candidate)
    {
        var fileName = Path.GetFileName(packagePath).ToLowerInvariant();
        var publisher = (candidate.Publisher ?? string.Empty).ToLowerInvariant();

        if (publisher.Contains("intel") || fileName.Contains("intel"))
        {
            yield return Plan("Intel-Silent", packagePath, "-s -norestart", 0.90);
            yield return Plan("Intel-Quiet", packagePath, "/quiet /norestart", 0.80);
        }

        if (publisher.Contains("nvidia") || fileName.Contains("nvidia"))
        {
            yield return Plan("NVIDIA-Silent", packagePath, "-s -noreboot", 0.88);
            yield return Plan("NVIDIA-Quiet", packagePath, "/s /noreboot", 0.76);
        }

        if (publisher.Contains("advanced micro devices") || publisher.Contains("amd") || fileName.Contains("amd"))
        {
            yield return Plan("AMD-Silent", packagePath, "-install -output screen -autoaccept -unattended", 0.85);
            yield return Plan("AMD-Quiet", packagePath, "/s", 0.70);
        }

        // Generic strategies, in descending confidence.
        yield return Plan("Generic-Quiet", packagePath, "/quiet /norestart", 0.68);
        yield return Plan("Generic-Silent", packagePath, "/silent /norestart", 0.64);
        yield return Plan("Generic-S", packagePath, "/S", 0.62);
        yield return Plan("Generic-s", packagePath, "-s", 0.58);
        yield return Plan("InnoSetup-VerySilent", packagePath, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART", 0.56);
        yield return Plan("NSIS-Silent", packagePath, "/S /NCRC", 0.52);
    }

    private static SilentInstallPlan Plan(string name, string packagePath, string args, double confidence)
        => new()
        {
            StrategyName = name,
            PackageType = PackageType.Exe,
            Executable = packagePath,
            Arguments = args,
            WorkingDirectory = Path.GetDirectoryName(packagePath),
            Confidence = confidence,
            Notes = "Best-effort silent install strategy. Test on representative hardware before broad rollout."
        };
}
