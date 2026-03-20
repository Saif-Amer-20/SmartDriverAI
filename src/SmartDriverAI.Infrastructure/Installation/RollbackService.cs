using System.Diagnostics;
using SmartDriverAI.Core.Models;

namespace SmartDriverAI.Infrastructure.Installation;

public sealed class RollbackService
{
    public async Task<int> ExecuteAsync(InstallSession session, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(session.RollbackCommand))
            return -1;

        var psi = new ProcessStartInfo("cmd.exe", $"/c {session.RollbackCommand}")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start rollback process.");
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
    }
}
