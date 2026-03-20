using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Logging;

namespace SmartDriverAI.Infrastructure.Installation;

public sealed class SilentInstallerService
{
    private readonly ProcessRunner _runner;

    public SilentInstallerService(ProcessRunner? runner = null)
    {
        _runner = runner ?? new ProcessRunner();
    }

    public async Task<InstallExecutionResult> ExecuteAsync(
        IEnumerable<SilentInstallPlan> plans,
        FileLogService log,
        CancellationToken cancellationToken = default)
    {
        ProcessRunResult? last = null;
        SilentInstallPlan? lastPlan = null;

        foreach (var plan in plans.OrderByDescending(x => x.Confidence))
        {
            lastPlan = plan;
            await log.WriteAsync($"Trying install strategy {plan.StrategyName}: {plan.Executable} {plan.Arguments}", cancellationToken);
            var result = await _runner.RunAsync(plan.Executable, plan.Arguments, plan.WorkingDirectory, cancellationToken);
            await log.WriteAsync($"Strategy {plan.StrategyName} exit={result.ExitCode}", cancellationToken);

            last = result;
            if (result.IsSuccess)
                return new InstallExecutionResult(plan, result);
        }

        return new InstallExecutionResult(lastPlan, last ?? new ProcessRunResult(-1, string.Empty, "No install plans were available."));
    }
}

public sealed record InstallExecutionResult(SilentInstallPlan? Plan, ProcessRunResult Result);
