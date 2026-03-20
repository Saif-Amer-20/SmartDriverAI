using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Installation;

public sealed class PnpUtilDriverInstaller
{
    private readonly ProcessRunner _runner;

    public PnpUtilDriverInstaller(ProcessRunner? runner = null)
    {
        _runner = runner ?? new ProcessRunner();
    }

    public async Task<int> BackupAllAsync(string backupFolder, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(backupFolder);
        var result = await _runner.RunAsync("pnputil", $"/export-driver * \"{backupFolder}\"", backupFolder, cancellationToken);
        return result.ExitCode;
    }

    public async Task<int> InstallInfAsync(string infPath, CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync("pnputil", $"/add-driver \"{infPath}\" /install", Path.GetDirectoryName(infPath), cancellationToken);
        return result.ExitCode;
    }

    public async Task<int> DeleteDriverAsync(string infName, CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync("pnputil", $"/delete-driver \"{infName}\" /uninstall /force", null, cancellationToken);
        return result.ExitCode;
    }
}
