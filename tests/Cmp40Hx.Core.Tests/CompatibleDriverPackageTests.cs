using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class CompatibleDriverPackageTests
    {
        [Fact]
        public void RequiresADisplayInfWithDirectDeviceSupport()
        {
            using (var dir = new TempDir())
            {
                var work = dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "Display.Driver", "work.inf");
                var other = dir.Write(SampleInf.Build("\"Other GPU\" = Section001, PCI\\VEN_10DE&DEV_1234"), "other.inf");
                var notDisplay = dir.Write(SampleInf.BuildWith(SampleInf.DefaultDriverVer, "Class = Net",
                    SampleInf.Amd64Section, SampleInf.Cmp40HxModelLine), "other-class.inf");

                Assert.Equal(dir.Path, CompatibleDriverPackage.Resolve(work).Folder);
                Assert.Null(CompatibleDriverPackage.Resolve(other));
                Assert.Null(CompatibleDriverPackage.Resolve(notDisplay));
                Assert.Null(CompatibleDriverPackage.Resolve(dir.Combine("missing.inf")));
            }
        }

        [Fact]
        public void OnlySuggestsAConfiguredUnambiguousNextProfile()
        {
            var status = new DriverStatus { Device = new CmpDeviceInfo(), Next = DriverProfile.Game };
            var work = new ResolvedDriver { Version = "32.0.16.2101" };
            var game = new ResolvedDriver { Version = work.Version };

            Assert.Equal(DriverProfile.None, CompatibleDriverPackage.Suggest(status, work, null));
            Assert.Equal(DriverProfile.None, CompatibleDriverPackage.Suggest(status, work, game));
            game.Version = "32.0.16.2100";
            Assert.Equal(DriverProfile.Game, CompatibleDriverPackage.Suggest(status, work, game));
            status.Device = null;
            Assert.Equal(DriverProfile.None, CompatibleDriverPackage.Suggest(status, work, game));
        }
    }
}
