using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class PreviousWorkPackageTests
    {
        [Theory]
        [InlineData(null, "32.0.16.2100")]
        [InlineData("32.0.16.2100", "32.0.16.2099")]
        [InlineData("32.0.16.2099", null)]
        public void FindsNearestOlderValidDownload(string current, string expected)
        {
            using (var dir = new TempDir())
            {
                WritePackage(dir, "621.01-desktop-win", "32.0.16.2101");
                WritePackage(dir, "621.01-desktop-win-alt", "32.0.16.2101");
                WritePackage(dir, "621.00-desktop-win", "32.0.16.2100");
                WritePackage(dir, "620.99-desktop-win", "32.0.16.2099");
                dir.Write("Invalid INF", "621.02-desktop-win", "invalid.inf");
                var config = new AppConfig();
                if (current != null) config.WorkInf = WritePackage(dir, "custom-work", current);

                var result = new DriverStatusService(new AppPaths(dir.Path), config).FindPreviousWorkPackage();

                Assert.Equal(expected, result?.Version);
                Assert.Equal(string.Empty, config.WorkDirectory);
            }
        }

        private static string WritePackage(TempDir dir, string folder, string version)
        {
            return dir.Write(SampleInf.BuildWith("DriverVer = 10/19/2026, " + version,
                SampleInf.DisplayClass, SampleInf.Amd64Section, SampleInf.Cmp40HxModelLine),
                folder, "Display.Driver", "nvidia.inf");
        }
    }
}
