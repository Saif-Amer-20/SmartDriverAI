using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Download;
using SmartDriverAI.Infrastructure.Extraction;
using SmartDriverAI.Infrastructure.Installation;
using SmartDriverAI.Infrastructure.Logging;
using SmartDriverAI.Infrastructure.Matching;
using SmartDriverAI.Infrastructure.Providers;

namespace SmartDriverAI.Infrastructure.Workflow;

public sealed class DriverWorkflowService
{
    private readonly CatalogAggregator _catalogAggregator;
    private readonly ISignatureVerifier _signatureVerifier;
    private readonly IFeedbackRepository _feedbackRepository;
    private readonly IInstallSessionRepository _sessionRepository;
    private readonly ISettingsStore _settingsStore;
    private readonly DriverRankingService _rankingService;
    private readonly PnpUtilDriverInstaller _installer;
    private readonly RollbackService _rollbackService;
    private readonly PackageExtractor _extractor;
    private readonly FileLogService _log;
    private readonly InfHardwareMatcher _matcher;
    private readonly MicrosoftCatalogResolver _catalogResolver;
    private readonly DriverPackageDownloader _downloader;
    private readonly SilentInstallerPlanner _planner;
    private readonly SilentInstallerService _silentInstaller;
    private readonly IntelligentDriverSearchService _intelligentSearch;

    public DriverWorkflowService(
        CatalogAggregator catalogAggregator,
        ISignatureVerifier signatureVerifier,
        IFeedbackRepository feedbackRepository,
        IInstallSessionRepository sessionRepository,
        ISettingsStore settingsStore,
        DriverRankingService rankingService,
        PnpUtilDriverInstaller installer,
        RollbackService rollbackService,
        PackageExtractor extractor,
        FileLogService log,
        InfHardwareMatcher matcher,
        MicrosoftCatalogResolver catalogResolver,
        DriverPackageDownloader downloader,
        SilentInstallerPlanner planner,
        SilentInstallerService silentInstaller,
        IntelligentDriverSearchService? intelligentSearch = null)
    {
        _catalogAggregator = catalogAggregator;
        _signatureVerifier = signatureVerifier;
        _feedbackRepository = feedbackRepository;
        _sessionRepository = sessionRepository;
        _settingsStore = settingsStore;
        _rankingService = rankingService;
        _installer = installer;
        _rollbackService = rollbackService;
        _extractor = extractor;
        _log = log;
        _matcher = matcher;
        _catalogResolver = catalogResolver;
        _downloader = downloader;
        _planner = planner;
        _silentInstaller = silentInstaller;
        _intelligentSearch = intelligentSearch ?? new IntelligentDriverSearchService(catalogResolver);
    }

    public async Task<IReadOnlyList<DriverCandidate>> SearchAndRankAsync(DeviceInfo device, DriverSelectionMode mode, CancellationToken cancellationToken = default)
    {
        await _log.WriteAsync($"Starting smart search for {device.Name}", cancellationToken);

        var settings = await _settingsStore.LoadAsync(cancellationToken);

        // Try standard aggregator first
        var all = (await _catalogAggregator.SearchAsync(device, settings, mode, cancellationToken)).ToList();

        // If no results or very few, use intelligent search
        if (all.Count < 3)
        {
            await _log.WriteAsync($"Standard search returned {all.Count} results. Trying intelligent search...", cancellationToken);
            var smartResults = await _intelligentSearch.SmartSearchAsync(device, cancellationToken);

            // Merge results, avoiding duplicates
            foreach (var smartResult in smartResults)
            {
                if (!all.Any(c => c.CatalogUpdateId == smartResult.CatalogUpdateId))
                {
                    all.Add(smartResult);
                }
            }

            await _log.WriteAsync($"Intelligent search added {smartResults.Count} more candidates", cancellationToken);
        }

        foreach (var candidate in all)
        {
            var key = GetPackageKey(candidate);
            candidate.FeedbackScore = (await _feedbackRepository.GetAsync(key, cancellationToken)).Score;
            candidate.VersionScore = NormalizeVersion(candidate.Version);
        }

        _rankingService.Rank(all, mode);
        var ranked = all.OrderByDescending(x => x.RankScore).ToList();

        await _log.WriteAsync($"Search complete: {ranked.Count} total candidates found and ranked", cancellationToken);
        return ranked;
    }

    public async Task<InstallSession> InstallCandidateAsync(
        DeviceInfo device,
        DriverCandidate candidate,
        string workspace,
        IProgress<WorkflowProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var backupFolder = Path.Combine(workspace, "backups", DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        var session = new InstallSession
        {
            DeviceName = device.Name,
            DeviceInstanceId = device.InstanceId,
            PackageName = candidate.PackageName,
            BackupFolder = backupFolder,
            Status = "Running"
        };
        session.Id = await _sessionRepository.InsertAsync(session, cancellationToken);

        try
        {
            Directory.CreateDirectory(workspace);
            await _log.WriteAsync($"Starting install for {device.Name} with {candidate.PackageName}", cancellationToken);

            progress?.Report(new WorkflowProgress { Percent = 5, Stage = "Resolve", Message = "Resolving download source" });
            await EnsureDownloadResolvedAsync(candidate, cancellationToken);

            progress?.Report(new WorkflowProgress { Percent = 20, Stage = "Download", Message = "Downloading driver package" });
            await EnsurePackageDownloadedAsync(candidate, workspace, progress, cancellationToken);
            await _log.WriteAsync($"Package ready: {candidate.PackagePath}", cancellationToken);

            progress?.Report(new WorkflowProgress { Percent = 40, Stage = "Extract", Message = "Extracting package and locating INF" });
            await EnsureExtractionAndInfAsync(device, candidate, workspace, cancellationToken);
            session.InfPath = candidate.InfPath;

            var signatureTarget = candidate.InfPath ?? candidate.PackagePath;
            if (string.IsNullOrWhiteSpace(signatureTarget))
                throw new FileNotFoundException("No installable target was resolved.");

            progress?.Report(new WorkflowProgress { Percent = 55, Stage = "Verify", Message = "Checking signature" });
            candidate.Signature = await _signatureVerifier.VerifyAsync(signatureTarget, cancellationToken);
            session.Notes = $"Publisher={candidate.Signature.Publisher}; Status={candidate.Signature.StatusText}";
            await _log.WriteAsync($"Signature check: valid={candidate.Signature.IsValid} publisher={candidate.Signature.Publisher}", cancellationToken);

            progress?.Report(new WorkflowProgress { Percent = 70, Stage = "Backup", Message = "Backing up current driver store" });
            var backupCode = await _installer.BackupAllAsync(backupFolder, cancellationToken);
            await _log.WriteAsync($"Backup exit code: {backupCode}", cancellationToken);

            progress?.Report(new WorkflowProgress { Percent = 82, Stage = "Install", Message = "Applying selected package" });
            var plans = _planner.BuildPlans(candidate);
            if (plans.Count == 0)
                throw new InvalidOperationException("No viable install strategy was produced for this package.");

            var execution = await _silentInstaller.ExecuteAsync(plans, _log, cancellationToken);
            var success = execution.Result.IsSuccess;

            // Special handling for access denied errors (exit code 5)
            if (!success && execution.Result.ExitCode == 5)
            {
                session.Status = "Failed (Access Denied - Administrator Required)";
                session.Notes = $"{session.Notes}; Strategy={execution.Plan?.StrategyName}; ExitCode=5 (REQUIRES ADMIN PRIVILEGES)";
            }
            else
            {
                session.Status = success ? "Succeeded" : $"Failed ({execution.Result.ExitCode})";
                session.Notes = $"{session.Notes}; Strategy={execution.Plan?.StrategyName}; ExitCode={execution.Result.ExitCode}";
            }

            session.RollbackCommand = !string.IsNullOrWhiteSpace(candidate.InfPath)
                ? $"pnputil /delete-driver \"{Path.GetFileName(candidate.InfPath)}\" /uninstall /force"
                : null;
            session.EndedAt = DateTimeOffset.UtcNow;
            await _sessionRepository.UpdateAsync(session, cancellationToken);

            // Record feedback (treat 3010 and 259 as success)
            var exitCode = execution.Result.ExitCode;
            var treatAsSuccess = success || exitCode == 3010 || exitCode == 259;
            await _feedbackRepository.RecordOutcomeAsync(GetPackageKey(candidate), treatAsSuccess, treatAsSuccess ? 0.0 : 0.35, cancellationToken);
            await _log.WriteAsync($"Install completed. Status={session.Status}", cancellationToken);

            // Enhanced progress messages
            var progressMessage = exitCode switch
            {
                3010 => "✅ SUCCESS - Please restart Windows to complete installation",
                259 => "ℹ️ Driver already installed - no changes needed",
                5 => "❌ FAILED: Access Denied - Run as Administrator required",
                _ => session.Status
            };
            progress?.Report(new WorkflowProgress { Percent = 100, Stage = "Complete", Message = progressMessage });

            // Throw exception for access denied to be caught by UI
            if (exitCode == 5)
            {
                throw new UnauthorizedAccessException("Driver installation requires administrator privileges. Please run SmartDriverAI as Administrator.");
            }

            return session;
        }
        catch (Exception ex)
        {
            session.Status = "Failed";
            session.EndedAt = DateTimeOffset.UtcNow;
            session.Notes = ex.ToString();
            await _sessionRepository.UpdateAsync(session, cancellationToken);
            await _feedbackRepository.RecordOutcomeAsync(GetPackageKey(candidate), false, 0.4, cancellationToken);
            await _log.WriteAsync($"Install failed: {ex}", cancellationToken);
            progress?.Report(new WorkflowProgress { Percent = 100, Stage = "Failed", Message = ex.Message });
            throw;
        }
    }

    public async Task<int> RollbackAsync(InstallSession session, CancellationToken cancellationToken = default)
    {
        await _log.WriteAsync($"Rollback requested for session {session.Id}", cancellationToken);
        var code = await _rollbackService.ExecuteAsync(session, cancellationToken);
        session.Status = code == 0 ? "RolledBack" : $"RollbackFailed ({code})";
        session.EndedAt = DateTimeOffset.UtcNow;
        await _sessionRepository.UpdateAsync(session, cancellationToken);
        await _log.WriteAsync($"Rollback completed with exit code {code}", cancellationToken);
        return code;
    }

    private async Task EnsureDownloadResolvedAsync(DriverCandidate candidate, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(candidate.DownloadUrl))
            return;

        if (candidate.ProviderName.Contains("MicrosoftCatalog", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(candidate.CatalogUpdateId))
        {
            await _log.WriteAsync($"Resolving download URL for update ID: {candidate.CatalogUpdateId}", cancellationToken);

            try
            {
                var resolved = await _catalogResolver.ResolveBestDownloadAsync(candidate, cancellationToken);
                if (resolved is null)
                {
                    await _log.WriteAsync($"Warning: Could not resolve download URL for {candidate.PackageName} (Update ID: {candidate.CatalogUpdateId})", cancellationToken);
                    throw new InvalidOperationException($"Could not resolve a direct Microsoft Catalog download URL for update {candidate.CatalogUpdateId}. The update may no longer be available or the catalog structure has changed.");
                }

                candidate.DownloadUrl = resolved.Url;
                candidate.DownloadFileName = resolved.FileName;
                candidate.PackageType = resolved.PackageType;
                await _log.WriteAsync($"Resolved download URL: {resolved.Url}", cancellationToken);
            }
            catch (HttpRequestException httpEx)
            {
                await _log.WriteAsync($"Network error while resolving download: {httpEx.Message}", cancellationToken);
                throw new InvalidOperationException($"Network error while accessing Microsoft Catalog: {httpEx.Message}", httpEx);
            }
        }
    }

    private async Task EnsurePackageDownloadedAsync(
        DriverCandidate candidate,
        string workspace,
        IProgress<WorkflowProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(candidate.PackagePath) && File.Exists(candidate.PackagePath))
            return;

        if (string.IsNullOrWhiteSpace(candidate.DownloadUrl))
        {
            await _log.WriteAsync($"Warning: No download URL available for {candidate.PackageName}", cancellationToken);
            return;
        }

        var downloadRoot = Path.Combine(workspace, "downloads");
        await _downloader.DownloadAsync(candidate, downloadRoot, progress, cancellationToken);
    }

    private async Task EnsureExtractionAndInfAsync(DeviceInfo device, DriverCandidate candidate, string workspace, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(candidate.InfPath) && File.Exists(candidate.InfPath))
            return;

        if (string.IsNullOrWhiteSpace(candidate.PackagePath))
        {
            await _log.WriteAsync($"Error: Package path is empty for {candidate.PackageName}. Download URL was: {candidate.DownloadUrl ?? "N/A"}", cancellationToken);
            throw new FileNotFoundException($"Driver package was not downloaded for {candidate.PackageName}. Check if the download URL is valid and accessible.");
        }

        if (candidate.PackageType is PackageType.Inf)
        {
            candidate.InfPath = candidate.PackagePath;
            return;
        }

        if (candidate.PackageType is PackageType.Cab or PackageType.Zip or PackageType.Msu or PackageType.Exe or PackageType.Msi)
        {
            candidate.ExtractedPath = await _extractor.ExtractAsync(candidate.PackagePath, Path.Combine(workspace, "extracted"), cancellationToken);
            candidate.InfPath = FindBestInf(device, candidate.ExtractedPath);
        }
    }

    private string FindBestInf(DeviceInfo device, string folder)
    {
        var candidates = new List<(string Path, MatchResult Match)>();

        foreach (var inf in Directory.EnumerateFiles(folder, "*.inf", SearchOption.AllDirectories))
        {
            var content = File.ReadAllText(inf);
            var match = _matcher.Match(device, content);
            candidates.Add((inf, match));
        }

        return candidates
            .Where(x => x.Match.IsMatch)
            .OrderByDescending(x => x.Match.Confidence)
            .Select(x => x.Path)
            .FirstOrDefault()
            ?? Directory.EnumerateFiles(folder, "*.inf", SearchOption.AllDirectories).FirstOrDefault()
            ?? string.Empty;
    }

    private static string GetPackageKey(DriverCandidate c)
        => $"{c.ProviderName}|{c.CatalogUpdateId}|{c.PackageName}|{c.Version}";

    private static double NormalizeVersion(string version)
    {
        if (Version.TryParse(version, out var v))
            return Math.Clamp(v.Build >= 0 ? (v.Major + (v.Minor / 10.0) + (v.Build / 1000.0)) / 10.0 : 0.5, 0, 1);
        return 0.5;
    }
}
