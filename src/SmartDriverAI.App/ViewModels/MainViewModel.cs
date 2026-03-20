using System.Collections.ObjectModel;
using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Logging;
using SmartDriverAI.Infrastructure.Scanning;
using SmartDriverAI.Infrastructure.Workflow;

namespace SmartDriverAI;

public sealed class MainViewModel : ObservableObject
{
    private readonly IDeviceScanner? _deviceScanner;
    private readonly DriverWorkflowService? _workflow;
    private readonly IInstallSessionRepository? _sessionRepository;
    private readonly ISettingsStore? _settingsStore;
    private readonly FileLogService? _logService;
    private readonly MissingDriverDetector? _missingDriverDetector;
    private readonly SmartDriverAI.Infrastructure.AI.DeviceExplainerService? _deviceExplainer;

    private DeviceInfo? _selectedDevice;
    private DriverCandidate? _selectedCandidate;
    private InstallSession? _selectedSession;
    private ProviderSettings _providerSettings = new();
    private string _logs = string.Empty;
    private string _status = "Ready";
    private double _progressValue;
    private DriverSelectionMode _selectionMode = DriverSelectionMode.Safe;
    private bool _showOnlyMissingDrivers;
    private List<DeviceInfo> _allDevices = new();

    public MainViewModel() { }

    public MainViewModel(
        IDeviceScanner deviceScanner,
        DriverWorkflowService workflow,
        IInstallSessionRepository sessionRepository,
        ISettingsStore settingsStore,
        FileLogService logService,
        MissingDriverDetector? missingDriverDetector = null,
        SmartDriverAI.Infrastructure.AI.DeviceExplainerService? deviceExplainer = null)
    {
        _deviceScanner = deviceScanner;
        _workflow = workflow;
        _sessionRepository = sessionRepository;
        _settingsStore = settingsStore;
        _logService = logService;
        _missingDriverDetector = missingDriverDetector ?? new MissingDriverDetector();
        _deviceExplainer = deviceExplainer;

        ScanDevicesCommand = new RelayCommand(ScanDevicesAsync);
        SearchDriversCommand = new RelayCommand(SearchDriversAsync, () => SelectedDevice is not null);
        InstallSelectedCommand = new RelayCommand(InstallSelectedAsync, () => SelectedDevice is not null && SelectedCandidate is not null);
        RollbackSessionCommand = new RelayCommand(RollbackSessionAsync, () => SelectedSession is not null);
        RefreshSessionsCommand = new RelayCommand(LoadSessionsAsync);
        SaveSettingsCommand = new RelayCommand(SaveSettingsAsync);
        RefreshLogsCommand = new RelayCommand(RefreshLogsAsync);
        ToggleFilterCommand = new RelayCommand(ToggleFilterAsync);
    }

    public ObservableCollection<DeviceInfo> Devices { get; } = new();
    public ObservableCollection<DriverCandidate> Candidates { get; } = new();
    public ObservableCollection<InstallSession> Sessions { get; } = new();

    public DeviceInfo? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (SetProperty(ref _selectedDevice, value))
                RaiseCommands();
        }
    }

    public DriverCandidate? SelectedCandidate
    {
        get => _selectedCandidate;
        set
        {
            if (SetProperty(ref _selectedCandidate, value))
                RaiseCommands();
        }
    }

    public InstallSession? SelectedSession
    {
        get => _selectedSession;
        set
        {
            if (SetProperty(ref _selectedSession, value))
                RaiseCommands();
        }
    }

    public ProviderSettings ProviderSettings
    {
        get => _providerSettings;
        set => SetProperty(ref _providerSettings, value);
    }

    public string Logs
    {
        get => _logs;
        set => SetProperty(ref _logs, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public double ProgressValue
    {
        get => _progressValue;
        set => SetProperty(ref _progressValue, value);
    }

    public DriverSelectionMode SelectionMode
    {
        get => _selectionMode;
        set => SetProperty(ref _selectionMode, value);
    }

    public bool ShowOnlyMissingDrivers
    {
        get => _showOnlyMissingDrivers;
        set
        {
            if (SetProperty(ref _showOnlyMissingDrivers, value))
                _ = ApplyDeviceFilterAsync();
        }
    }

    public RelayCommand ScanDevicesCommand { get; } = new(() => { });
    public RelayCommand SearchDriversCommand { get; } = new(() => { });
    public RelayCommand InstallSelectedCommand { get; } = new(() => { });
    public RelayCommand RollbackSessionCommand { get; } = new(() => { });
    public RelayCommand RefreshSessionsCommand { get; } = new(() => { });
    public RelayCommand SaveSettingsCommand { get; } = new(() => { });
    public RelayCommand RefreshLogsCommand { get; } = new(() => { });
    public RelayCommand ToggleFilterCommand { get; } = new(() => { });

    public async Task InitializeAsync()
    {
        if (_settingsStore is not null)
            ProviderSettings = await _settingsStore.LoadAsync();
        await LoadSessionsAsync();
        await RefreshLogsAsync();
    }

    private async Task ScanDevicesAsync()
    {
        if (_deviceScanner is null) return;

        Status = "Scanning devices...";
        var devices = await _deviceScanner.ScanAsync();
        _allDevices = devices.ToList();

        // Enrich device information with icons and translations
        Status = "Analyzing device information...";
        foreach (var device in _allDevices)
        {
            device.DeviceIcon = DeviceIconHelper.GetDeviceIcon(device.DeviceType, device.Class ?? "");
            device.DeviceTypeArabic = DeviceIconHelper.GetDeviceTypeArabic(device.DeviceType, device.Class ?? "");
            device.ProblemExplanation = DeviceIconHelper.GetProblemExplanation(device.DriverStatus ?? "", device.HasProblem);
        }

        // Get intelligent explanations
        if (_deviceExplainer is not null)
        {
            Status = "Generating device descriptions...";
            await _deviceExplainer.ExplainDevicesAsync(_allDevices);
        }
        else
        {
            // Fallback to static explanations
            foreach (var device in _allDevices)
            {
                device.DevicePurpose = DeviceIconHelper.GetDevicePurpose(device.Class ?? "", device.DeviceType);
            }
        }

        await ApplyDeviceFilterAsync();

        Status = ShowOnlyMissingDrivers 
            ? $"Found {Devices.Count} devices needing drivers (of {_allDevices.Count} total)"
            : $"Scanned {Devices.Count} devices";
    }

    private async Task ApplyDeviceFilterAsync()
    {
        if (_missingDriverDetector is null)
        {
            Devices.Clear();
            foreach (var device in _allDevices)
                Devices.Add(device);
            return;
        }

        Devices.Clear();

        if (ShowOnlyMissingDrivers)
        {
            var problematicDevices = await _missingDriverDetector.DetectDevicesNeedingDriversAsync(_allDevices);
            foreach (var device in problematicDevices)
                Devices.Add(device);
        }
        else
        {
            foreach (var device in _allDevices)
                Devices.Add(device);
        }
    }

    private async Task ToggleFilterAsync()
    {
        ShowOnlyMissingDrivers = !ShowOnlyMissingDrivers;
    }

    private async Task SearchDriversAsync()
    {
        if (_workflow is null || SelectedDevice is null) return;
        Candidates.Clear();
        var items = await _workflow.SearchAndRankAsync(SelectedDevice, SelectionMode);
        foreach (var item in items)
            Candidates.Add(item);
        Status = $"Found {Candidates.Count} candidates for {SelectedDevice.Name}";
    }

    private async Task InstallSelectedAsync()
    {
        if (_workflow is null || SelectedDevice is null || SelectedCandidate is null || ProviderSettings is null) return;

        try
        {
            var deviceName = SelectedDevice.DisplayName ?? SelectedDevice.Name ?? "Unknown";
            Status = $"🔄 جاري تثبيت التعريف لـ {deviceName}...";

            var progress = new Progress<WorkflowProgress>(p =>
            {
                ProgressValue = p.Percent;
                Status = $"🔄 {p.Stage}: {p.Message}";
            });

            var session = await _workflow.InstallCandidateAsync(SelectedDevice, SelectedCandidate, ProviderSettings.WorkspacePath, progress);
            Sessions.Insert(0, session);
            SelectedSession = session;
            await RefreshLogsAsync();

            Status = session.Status == "Completed"
                ? $"✅ تم التثبيت بنجاح لـ {deviceName}"
                : $"⚠️ التثبيت: {session.Status}";
            ProgressValue = 100;
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Could not resolve"))
        {
            Status = $"❌ فشل: لا يمكن تحميل حزمة التعريف. {ex.Message}";
            ProgressValue = 0;
            await RefreshLogsAsync();
        }
        catch (Exception ex)
        {
            Status = $"❌ فشل التثبيت: {ex.Message}";
            ProgressValue = 0;
            await RefreshLogsAsync();
        }
    }

    private async Task RollbackSessionAsync()
    {
        if (_workflow is null || SelectedSession is null) return;

        try
        {
            Status = $"Rolling back driver: {SelectedSession.PackageName}...";
            var code = await _workflow.RollbackAsync(SelectedSession);

            Status = code == 0 
                ? "Rollback successful" 
                : $"Rollback failed (exit code: {code})";

            await LoadSessionsAsync();
            await RefreshLogsAsync();
        }
        catch (Exception ex)
        {
            Status = $"Rollback failed: {ex.Message}";
            await _logService?.WriteAsync($"Rollback failed: {ex}");
        }
    }

    private async Task LoadSessionsAsync()
    {
        if (_sessionRepository is null) return;
        Sessions.Clear();
        foreach (var session in await _sessionRepository.GetRecentAsync())
            Sessions.Add(session);
    }

    private async Task SaveSettingsAsync()
    {
        if (_settingsStore is null || ProviderSettings is null) return;

        try
        {
            await _settingsStore.SaveAsync(ProviderSettings);
            Status = "✅ Settings saved successfully";
        }
        catch (Exception ex)
        {
            Status = $"❌ Failed to save settings: {ex.Message}";
            await _logService?.WriteAsync($"Settings save failed: {ex}");
        }
    }

    private async Task RefreshLogsAsync()
    {
        if (_logService is null) return;
        Logs = await _logService.ReadRecentAsync();
    }

    private void RaiseCommands()
    {
        SearchDriversCommand.RaiseCanExecuteChanged();
        InstallSelectedCommand.RaiseCanExecuteChanged();
        RollbackSessionCommand.RaiseCanExecuteChanged();
    }
}
