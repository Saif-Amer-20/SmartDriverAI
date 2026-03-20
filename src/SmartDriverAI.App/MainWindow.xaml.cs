using System.IO;
using System.Windows;
using SmartDriverAI.Core.Interfaces;
using SmartDriverAI.Infrastructure.Download;
using SmartDriverAI.Infrastructure.Extraction;
using SmartDriverAI.Infrastructure.Installation;
using SmartDriverAI.Infrastructure.Logging;
using SmartDriverAI.Infrastructure.Matching;
using SmartDriverAI.Infrastructure.Persistence;
using SmartDriverAI.Infrastructure.Providers;
using SmartDriverAI.Infrastructure.Scanning;
using SmartDriverAI.Infrastructure.Security;
using SmartDriverAI.Infrastructure.Workflow;

namespace SmartDriverAI;

public partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }

    public MainWindow()
    {
        InitializeComponent();
        ViewModel = CreateViewModel();
        DataContext = ViewModel;
        Loaded += async (_, _) => await ViewModel.InitializeAsync();
    }

    private static MainViewModel CreateViewModel()
    {
        var rootPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SmartDriverAI");
        Directory.CreateDirectory(rootPath);

        var dbPath = Path.Combine(rootPath, "smartdriverai.db");

        var deviceScanner = new CompositeDeviceScanner(new PowerShellDeviceScanner(), new WmiDeviceScanner());
        var sessionRepository = new SqliteInstallSessionRepository(dbPath);
        var settingsStore = new JsonSettingsStore(rootPath);
        var logService = new FileLogService(rootPath);
        var feedbackRepository = new SqliteFeedbackRepository(dbPath);
        var missingDriverDetector = new MissingDriverDetector();

        var providers = new IDriverProvider[]
        {
            new MicrosoftCatalogProvider()
        };

        var catalogResolver = new MicrosoftCatalogResolver();
        var intelligentSearch = new IntelligentDriverSearchService(catalogResolver);
        var deviceExplainer = new SmartDriverAI.Infrastructure.AI.DeviceExplainerService(logService);

        var workflow = new DriverWorkflowService(
            new CatalogAggregator(providers),
            new PowerShellSignatureVerifier(),
            feedbackRepository,
            sessionRepository,
            settingsStore,
            new DriverRankingService(),
            new PnpUtilDriverInstaller(),
            new RollbackService(),
            new PackageExtractor(),
            logService,
            new InfHardwareMatcher(),
            catalogResolver,
            new DriverPackageDownloader(),
            new SilentInstallerPlanner(),
            new SilentInstallerService(),
            intelligentSearch);

        return new MainViewModel(deviceScanner, workflow, sessionRepository, settingsStore, logService, missingDriverDetector);
    }
}
