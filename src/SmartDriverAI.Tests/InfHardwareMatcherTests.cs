using SmartDriverAI.Core.Models;
using SmartDriverAI.Infrastructure.Matching;
using Xunit;

namespace SmartDriverAI.Tests;

public sealed class InfHardwareMatcherTests
{
    [Fact]
    public void Exact_hardware_id_should_score_higher_than_compatible_id()
    {
        var matcher = new InfHardwareMatcher();
        var device = new DeviceInfo
        {
            HardwareIds = new() { "PCI\\VEN_8086&DEV_15B8&SUBSYS_00008086" },
            CompatibleIds = new() { "PCI\\VEN_8086&DEV_15B8" }
        };
        var inf = "PCI\\VEN_8086&DEV_15B8&SUBSYS_00008086";
        var result = matcher.Match(device, inf);
        Assert.True(result.IsMatch);
        Assert.Equal("ExactHardwareId", result.Specificity);
        Assert.Equal(1.0, result.Confidence);
    }
}
