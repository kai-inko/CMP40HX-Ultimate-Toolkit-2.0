using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class DriverFolderResolverTests
    {
        [Fact]
        public void MissingFolder_Throws()
        {
            var ex = Assert.Throws<ToolkitException>(() => DriverFolderResolver.Resolve(@"C:\does\not\exist\anywhere"));
            Assert.Equal(ToolkitError.DriverFolderNotFound, ex.Error);
        }

        [Fact]
        public void FolderWithoutInf_Throws()
        {
            using (var dir = new TempDir())
            {
                dir.Write("hello", "readme.txt");
                var ex = Assert.Throws<ToolkitException>(() => DriverFolderResolver.Resolve(dir.Path));
                Assert.Equal(ToolkitError.DriverFolderHasNoInf, ex.Error);
            }
        }

        [Fact]
        public void InfWithoutCmp40HxEntry_Throws()
        {
            using (var dir = new TempDir())
            {
                dir.Write(SampleInf.Build("\"Other\" = S, PCI\\VEN_10DE&DEV_2184"), "Display.Driver", "nvaci.inf");
                var ex = Assert.Throws<ToolkitException>(() => DriverFolderResolver.Resolve(dir.Path));
                Assert.Equal(ToolkitError.DriverFolderNoMatchingInf, ex.Error);
            }
        }

        [Fact]
        public void InfWithoutDriverVer_IsIgnored()
        {
            using (var dir = new TempDir())
            {
                dir.Write(SampleInf.BuildWith(null, SampleInf.DisplayClass, SampleInf.Amd64Section, SampleInf.Cmp40HxModelLine),
                    "Display.Driver", "nvaci.inf");
                var ex = Assert.Throws<ToolkitException>(() => DriverFolderResolver.Resolve(dir.Path));
                Assert.Equal(ToolkitError.DriverFolderNoMatchingInf, ex.Error);
            }
        }

        [Fact]
        public void NonDisplayInf_IsIgnored()
        {
            using (var dir = new TempDir())
            {
                dir.Write(SampleInf.BuildWith(SampleInf.DefaultDriverVer, "Class = Net", SampleInf.Amd64Section, SampleInf.Cmp40HxModelLine),
                    "nvnet.inf");
                var ex = Assert.Throws<ToolkitException>(() => DriverFolderResolver.Resolve(dir.Path));
                Assert.Equal(ToolkitError.DriverFolderNoMatchingInf, ex.Error);
            }
        }

        [Fact]
        public void SingleMatch_IsResolved()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "Display.Driver", "nvaci.inf");
                dir.Write(SampleInf.Build("\"Other\" = S, PCI\\VEN_10DE&DEV_2184"), "Display.Driver", "other.inf");

                ResolvedDriver result = DriverFolderResolver.Resolve(dir.Path);

                Assert.Equal(Path.GetFullPath(inf), result.InfPath, StringComparer.OrdinalIgnoreCase);
                Assert.Equal("32.0.16.2101", result.Version);
                Assert.Equal(Path.GetFullPath(dir.Path), result.Folder, StringComparer.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public void QuotedPath_IsAccepted()
        {
            using (var dir = new TempDir())
            {
                dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "nvaci.inf");
                ResolvedDriver result = DriverFolderResolver.Resolve("  \"" + dir.Path + "\"  ");
                Assert.Equal("32.0.16.2101", result.Version);
            }
        }

        [Fact]
        public void SeveralMatches_ThrowsInsteadOfGuessing()
        {
            using (var dir = new TempDir())
            {
                dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "a", "nvaci.inf");
                dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "b", "nvaci.inf");

                var ex = Assert.Throws<ToolkitException>(() => DriverFolderResolver.Resolve(dir.Path));

                Assert.Equal(ToolkitError.DriverFolderMultipleMatches, ex.Error);
                Assert.Equal(2, ex.Details.Count);
            }
        }

        [Fact]
        public void TryResolve_ReturnsNullInsteadOfThrowing()
        {
            Assert.Null(DriverFolderResolver.TryResolve(null));
            Assert.Null(DriverFolderResolver.TryResolve(@"C:\does\not\exist\anywhere"));
            using (var dir = new TempDir())
            {
                dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "nvaci.inf");
                Assert.NotNull(DriverFolderResolver.TryResolve(dir.Path));
            }
        }

        [Fact]
        public void GetFolderFromInf_StepsOutOfDisplayDriver()
        {
            string withDisplay = Path.Combine(@"C:\pkg", "Display.Driver", "nvaci.inf");
            string without = Path.Combine(@"C:\pkg", "sub", "x.inf");

            Assert.Equal(@"C:\pkg", DriverFolderResolver.GetFolderFromInf(withDisplay));
            Assert.Equal(@"C:\pkg\sub", DriverFolderResolver.GetFolderFromInf(without));
            Assert.Equal(@"C:\pkg", DriverFolderResolver.GetFolderFromInf(Path.Combine(@"C:\pkg", "DISPLAY.DRIVER", "a.inf")));
            Assert.Equal(string.Empty, DriverFolderResolver.GetFolderFromInf(null));
            Assert.Equal(string.Empty, DriverFolderResolver.GetFolderFromInf(""));
        }
    }

    public class GameInstallPlannerTests
    {
        [Fact]
        public void InfWithCmp40HxEntry_UsesCompatibleMode()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build(SampleInf.Cmp40HxModelLine), "a.inf");
                GameInstallPlan plan = GameInstallPlanner.Plan(inf, "anything");
                Assert.Equal(InstallMode.Compatible, plan.Mode);
                Assert.Equal(string.Empty, plan.ModelName);
            }
        }

        [Fact]
        public void InfWithOnlyAnotherModel_UsesForcedModelMode()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build("\"NVIDIA GeForce GTX 1660 SUPER\" = S, PCI\\VEN_10DE&DEV_21C4"), "a.inf");
                GameInstallPlan plan = GameInstallPlanner.Plan(inf, "NVIDIA GeForce GTX 1660 SUPER");
                Assert.Equal(InstallMode.ForcedModel, plan.Mode);
                Assert.Equal("NVIDIA GeForce GTX 1660 SUPER", plan.ModelName);
            }
        }

        [Fact]
        public void UnknownModel_Throws()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build("\"NVIDIA GeForce GTX 1660 SUPER\" = S, PCI\\VEN_10DE&DEV_21C4"), "a.inf");
                Assert.Equal(ToolkitError.GameModelNotInInf,
                    Assert.Throws<ToolkitException>(() => GameInstallPlanner.Plan(inf, "RTX 4090")).Error);
                Assert.Equal(ToolkitError.GameModelNotInInf,
                    Assert.Throws<ToolkitException>(() => GameInstallPlanner.Plan(inf, "")).Error);
            }
        }

        [Fact]
        public void MissingInf_Throws()
        {
            Assert.Equal(ToolkitError.GameInfMissing,
                Assert.Throws<ToolkitException>(() => GameInstallPlanner.Plan(@"C:\does\not\exist.inf", "x")).Error);
            Assert.Equal(ToolkitError.GameInfMissing,
                Assert.Throws<ToolkitException>(() => GameInstallPlanner.Plan("", "x")).Error);
        }
    }
}
