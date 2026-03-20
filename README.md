# SmartDriverAI - Intelligent Driver Manager

![.NET 8](https://img.shields.io/badge/.NET-8.0-purple)
![Platform](https://img.shields.io/badge/platform-Windows-blue)
![License](https://img.shields.io/badge/license-MIT-green)
![WPF](https://img.shields.io/badge/UI-WPF-blue)

## 🚀 Overview

**SmartDriverAI** is an intelligent Windows driver management application that automates the process of detecting, downloading, and installing device drivers. Built with .NET 8 and WPF, it provides a modern, user-friendly interface for managing hardware drivers with advanced features like AI-powered device explanations, automatic driver matching, and safe installation workflows.

### Why SmartDriverAI?

Managing device drivers can be frustrating and time-consuming. SmartDriverAI solves this by:
- **Automatically detecting** all devices on your system
- **Intelligently matching** drivers from official sources
- **Safely installing** drivers with verification and rollback capabilities
- **Explaining** what each device does and why it needs drivers (in English and Arabic!)
- **Tracking** installation history for troubleshooting

## ✨ Key Features

### 🔍 Smart Device Detection
- Comprehensive device scanning using WMI and PowerShell
- Identifies missing or outdated drivers
- Detects hardware IDs, vendor information, and device status
- Supports filtering to show only problematic devices

### 🎯 Intelligent Driver Matching
- Multiple driver source providers (Microsoft Catalog, official OEM sources)
- Advanced INF file parsing and hardware ID matching
- Confidence scoring and stability ranking
- Automatic driver selection modes (Safe, Balanced, Latest)

### 🛡️ Security & Safety
- Digital signature verification for all drivers
- Administrator privilege management
- Complete rollback capabilities
- Backup of existing driver configurations
- Installation session tracking

### 🤖 AI-Powered Features
- Device purpose explanation service
- Intelligent driver search optimization
- Automatic problem diagnosis
- Context-aware recommendations

### 📦 Silent Installation
- Multiple installation strategies (PnPUtil, EXE, MSI, MSU)
- Exit code handling (success, reboot required, already installed)
- Progress tracking and detailed logging
- Access denied detection with helpful prompts

### 🌍 Bilingual Support
- Full English interface
- Arabic device type translations
- Localized status messages and explanations

### 📊 Session Management
- Complete installation history
- Rollback commands for each installation
- Success/failure tracking with detailed notes
- Feedback system for driver quality

## 🏗️ Architecture

SmartDriverAI follows a clean, modular architecture:

```
SmartDriverAI/
├── SmartDriverAI.App/          # WPF UI Layer
│   ├── ViewModels/             # MVVM ViewModels
│   ├── Helpers/                # UI Helper classes
│   └── Converters/             # XAML value converters
├── SmartDriverAI.Core/         # Domain Models & Interfaces
│   ├── Models/                 # Domain entities
│   ├── Interfaces/             # Service contracts
│   └── Enums/                  # Type definitions
├── SmartDriverAI.Infrastructure/  # Business Logic & Services
│   ├── AI/                     # AI-powered services
│   ├── Download/               # Driver download services
│   ├── Extraction/             # Package extraction
│   ├── Installation/           # Silent installer services
│   ├── Logging/                # File logging
│   ├── Matching/               # Hardware ID matching
│   ├── Persistence/            # SQLite repositories
│   ├── Providers/              # Driver source providers
│   ├── Scanning/               # Device detection
│   ├── Security/               # Signature verification
│   └── Workflow/               # Orchestration services
└── SmartDriverAI.Tests/        # Unit & Integration Tests
```

### Design Patterns Used
- **MVVM** (Model-View-ViewModel) for UI separation
- **Repository Pattern** for data persistence
- **Strategy Pattern** for installation methods
- **Factory Pattern** for service creation
- **Dependency Injection** throughout

## 🔧 Technical Stack

- **Framework**: .NET 8.0
- **UI**: WPF (Windows Presentation Foundation)
- **Database**: SQLite (for sessions and feedback)
- **Language**: C# 12.0
- **Patterns**: Clean Architecture, MVVM
- **Tools**: PowerShell integration, WMI queries

## 📋 Prerequisites

- **Operating System**: Windows 10/11 (x64)
- **Runtime**: .NET 8.0 Runtime or SDK
- **Permissions**: Administrator privileges (required for driver installation)
- **Disk Space**: ~100 MB for application + space for downloaded drivers

## 🚀 Getting Started

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/yourusername/SmartDriverAI.git
   cd SmartDriverAI
   ```

2. **Build the solution**
   ```bash
   dotnet build SmartDriverAI.sln --configuration Release
   ```

3. **Run the application**
   ```bash
   cd src\SmartDriverAI.App\bin\Release\net8.0-windows
   SmartDriverAI.exe
   ```

### First Run

1. **Launch as Administrator** (right-click → "Run as administrator")
2. Click **"Scan Devices"** to detect all hardware
3. Enable **"Show only devices needing drivers"** to filter problematic devices
4. Select a device from the list
5. Click **"Search Drivers"** to find compatible drivers
6. Review the driver candidates and select the best match
7. Click **"Install Selected"** to install the driver

## 📖 Usage Guide

### Scanning Devices
The application can scan your system using two methods:
- **WMI Scanner**: Fast, uses Windows Management Instrumentation
- **PowerShell Scanner**: More detailed, uses `Get-PnpDevice` cmdlets

Results show:
- Device name with icon (🖥️ displays, 🔊 audio, 🌐 network, etc.)
- Driver status and version
- Hardware and compatible IDs
- Problem indicators with explanations

### Searching for Drivers
When you search for drivers, SmartDriverAI:
1. Queries multiple provider sources (Microsoft Catalog, etc.)
2. Matches drivers against hardware IDs
3. Scores each candidate by confidence and stability
4. Ranks drivers based on your selection mode:
   - **Safe**: Prefers official, well-tested drivers
   - **Balanced**: Mix of stability and recency
   - **Latest**: Prioritizes newest versions

### Installing Drivers
The installation process:
1. Downloads the driver package
2. Extracts if compressed (ZIP, CAB, EXE)
3. Locates INF files and verifies signatures
4. Backs up current driver configuration
5. Executes installation using the best strategy
6. Handles special exit codes (3010 = reboot needed, 259 = already installed)
7. Records session for potential rollback

### Rollback
If a driver causes issues:
1. Go to the **Sessions** tab
2. Select the problematic installation
3. Click **"Rollback"**
4. The application will execute the saved rollback command

## 🎨 UI Features

- **Modern, clean interface** with rounded corners and subtle shadows
- **Color-coded status indicators**:
  - Green (✅): Working correctly
  - Orange (⚠️): Needs attention
  - Red (❌): Critical issue
- **Real-time progress tracking** with percentage and stage indicators
- **Detailed logging** tab for troubleshooting
- **Responsive layout** that adapts to window size

## 🗂️ Data Storage

SmartDriverAI stores data in:
- **Installation Sessions**: `sessions.db` (SQLite)
- **Driver Feedback**: `feedback.db` (SQLite)
- **Settings**: `settings.json`
- **Logs**: `smartdriverai_YYYYMMDD.log`
- **Downloads**: `Downloads\` folder
- **Extracted**: `Extracted\` folder
- **Backups**: `Backups\` folder

All data is stored in the application directory.

## 🔐 Security Considerations

### Digital Signatures
All drivers are verified using PowerShell's `Get-AuthenticodeSignature`:
- Checks publisher information
- Validates certificate chain
- Reports signature status (Valid, Invalid, NotSigned)

### Administrator Requirements
Driver installation requires admin privileges because:
- PnPUtil requires elevated permissions
- System driver store modifications need admin access
- Registry changes for device configuration

The app detects access denied errors (exit code 5) and prompts accordingly.

## 🛠️ Core Components

### 1. Microsoft Update Catalog Resolver
**Location**: `src/SmartDriverAI.Infrastructure/Providers/MicrosoftCatalogResolver.cs`

- Searches against `Search.aspx?q=...`
- Resolves direct package URLs through `DownloadDialog.aspx`
- Parses `download.windowsupdate.com` / `catalog.s.download.windowsupdate.com` links

### 2. Download Pipeline
**Location**: `src/SmartDriverAI.Infrastructure/Download/DriverPackageDownloader.cs`

- Streams packages to disk with progress
- Infers file names from HTTP headers or URLs
- Preserves package type metadata

### 3. Silent Installer Strategies
**Locations**: 
- `src/SmartDriverAI.Infrastructure/Installation/SilentInstallerPlanner.cs`
- `src/SmartDriverAI.Infrastructure/Installation/SilentInstallerService.cs`

- Uses `pnputil` when an INF is available
- Uses `msiexec /qn` for MSI
- Uses `wusa /quiet` for MSU
- Tries vendor-specific and generic silent switches for EXE packages

### 4. Workflow Orchestration
**Location**: `src/SmartDriverAI.Infrastructure/Workflow/DriverWorkflowService.cs`

Complete end-to-end workflow:
1. Scan devices
2. Search providers
3. Rank candidates
4. Resolve direct download
5. Download package
6. Extract if needed
7. Find best INF if present
8. Verify signature
9. Back up current driver store
10. Install via best silent strategy

## 🐛 Troubleshooting

### "Access Denied" Errors
- **Solution**: Run the application as Administrator

### Drivers Not Found
- **Possible causes**:
  - Device has rare/custom hardware IDs
  - No official drivers available online
  - Network connectivity issues
- **Solution**: Try manual driver download from manufacturer

### Installation Failed
- Check the **Logs** tab for detailed error messages
- Common issues:
  - Incompatible driver version
  - Missing dependencies
  - Conflicting existing drivers
- **Solution**: Try rollback and install a different candidate

### Database Locked Errors
- **Cause**: Multiple instances running
- **Solution**: Close all instances and restart

## 🛠️ Development

### Building from Source

```bash
# Restore dependencies
dotnet restore

# Build all projects
dotnet build --configuration Debug

# Run tests
dotnet test

# Publish release
dotnet publish src\SmartDriverAI.App\SmartDriverAI.App.csproj -c Release -r win-x64 --self-contained
```

### Project Structure
- `SmartDriverAI.Core`: Domain models, interfaces, and enums
- `SmartDriverAI.Infrastructure`: Service implementations
- `SmartDriverAI.App`: WPF user interface
- `SmartDriverAI.Tests`: Unit and integration tests

### Adding New Driver Providers
Implement `IDriverProvider` interface:
```csharp
public interface IDriverProvider
{
    Task<IReadOnlyList<DriverCandidate>> SearchAsync(
        DeviceInfo device, 
        CancellationToken cancellationToken = default);
}
```

Register in `CatalogAggregator` or `MainWindow` dependency injection setup.

## 📝 Roadmap & Future Enhancements

### Planned Features
- [ ] Cloud-based driver repository
- [ ] Scheduled automatic driver updates
- [ ] Driver backup export/import
- [ ] Multi-language support (beyond English/Arabic)
- [ ] Command-line interface for automation
- [ ] Driver comparison tool
- [ ] System restore point creation before installation
- [ ] Integration with Windows Update
- [ ] GPU driver optimization recommendations
- [ ] Network driver priority handling

### Known Limitations & Production Considerations

⚠️ **Important Reality Check**: This is **not** a finished commercial updater yet.

The hardest remaining production risks are:
- **Microsoft Catalog markup can change without warning** - Web scraping is fragile
- **Vendor EXE installers do not share one universal silent switch** - Requires extensive testing
- **Signature validation is only as good as the selected verification component** - False positives possible
- **Rollback is strongest for INF-based installs, weaker for arbitrary EXE flows** - Not all installations are reversible
- **Windows-only** (no Linux/Mac support)
- **Requires internet connection** for driver search
- **Some OEM-specific drivers may not be available** in public catalogs
- **Chinese/Korean hardware IDs** may have limited matching

## 🤝 Contributing

Contributions are welcome! Please:
1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

### Code Style
- Follow C# naming conventions
- Use nullable reference types
- Write XML documentation for public APIs
- Add unit tests for new features
- Keep methods focused and single-purpose

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- **Microsoft Catalog** for driver repository access
- **WMI/PowerShell teams** for comprehensive device APIs
- **PnPUtil** for driver installation capabilities
- The open-source community for inspiration and tools

## 📧 Contact & Support

- **Issues**: Please use GitHub Issues for bug reports
- **Discussions**: Use GitHub Discussions for questions and ideas
- **Email**: support@smartdriverai.com (if applicable)

## ⚠️ Disclaimer

SmartDriverAI automates driver installation but cannot guarantee compatibility with all hardware configurations. Always:
- Create a system restore point before installing drivers
- Backup important data
- Review driver details before installation
- Test critical devices after driver updates

**Use at your own risk.** The developers are not responsible for any system damage or data loss.

---

**Made with ❤️ for the Windows community**

*SmartDriverAI - Making driver management intelligent and effortless*
11. store session + feedback

## Practical next step

If you continue to , the right focus is:
- native `WinVerifyTrust`
- stronger `INF` scoring with section/platform awareness
- hardware-specific allow/block rules
- full MVVM wiring in WinUI
- telemetry-backed learning from real install outcomes
