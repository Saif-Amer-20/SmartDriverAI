using System;
using SmartDriverAI.Core.Enums;
using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Installation;
using Xunit;

namespace SmartDriverAI.Tests;

public sealed class SilentInstallerPlannerTests
{
    [Fact]
    public void Msi_package_should_create_msiexec_plan()
    {
        var planner = new SilentInstallerPlanner();
        var candidate = new DriverCandidate
        {
            PackagePath = @"C:\temp\driver.msi",
            PackageType = PackageType.Msi,
            Publisher = "Intel Corporation"
        };

        var plans = planner.BuildPlans(candidate);

        Assert.Contains(plans, x => x.Executable.Equals("msiexec", StringComparison.OrdinalIgnoreCase));
    }
}
