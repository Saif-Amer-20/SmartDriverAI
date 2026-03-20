using SmartDriverAI.Infrastructure.Providers;
using Xunit;

namespace SmartDriverAI.Tests;

public sealed class MicrosoftCatalogHtmlParserTests
{
    [Fact]
    public void ParseDownloadDialog_should_extract_direct_windowsupdate_links()
    {
        var html = """
            <script>
              var downloadInformation = [];
              downloadInformation[0] = "https://catalog.s.download.windowsupdate.com/d/msdownload/update/driver/drvs/2026/01/example.cab";
            </script>
            """;

        var parser = new MicrosoftCatalogHtmlParser();
        var items = parser.ParseDownloadDialog(html, "12345678-1234-1234-1234-123456789012");

        Assert.Single(items);
        Assert.EndsWith(".cab", items[0].FileName);
    }
}
