using System;
using System.IO;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class InfFileTests
    {
        private const string HwId = Cmp40HxConstants.HardwareId;

        [Fact]
        public void DriverVersion_TakesThePartAfterTheComma()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build(), "a.inf");
                Assert.Equal("32.0.16.2101", InfFile.GetDriverVersion(inf));
            }
        }

        [Fact]
        public void DriverVersion_WithoutComma_ReturnsWholeValue()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.BuildWith("DriverVer = 1.2.3", SampleInf.DisplayClass, SampleInf.Amd64Section), "a.inf");
                Assert.Equal("1.2.3", InfFile.GetDriverVersion(inf));
            }
        }

        [Fact]
        public void DriverVersion_Missing_ReturnsEmpty()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.BuildWith(null, SampleInf.DisplayClass, SampleInf.Amd64Section), "a.inf");
                Assert.Equal(string.Empty, InfFile.GetDriverVersion(inf));
            }
        }

        [Fact]
        public void DriverVersion_MissingFileOrPath_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, InfFile.GetDriverVersion(null));
            Assert.Equal(string.Empty, InfFile.GetDriverVersion(@"C:\does\not\exist.inf"));
        }

        [Fact]
        public void IsDisplayClass_DetectsClassLine()
        {
            using (var dir = new TempDir())
            {
                string display = dir.Write(SampleInf.Build(), "d.inf");
                string net = dir.Write(SampleInf.BuildWith(SampleInf.DefaultDriverVer, "Class = Net", SampleInf.Amd64Section), "n.inf");
                Assert.True(InfFile.IsDisplayClass(display));
                Assert.False(InfFile.IsDisplayClass(net));
            }
        }

        [Theory]
        [InlineData("\"NVIDIA CMP 40HX\" = Section001, PCI\\VEN_10DE&DEV_1F0B")]
        [InlineData("\"NVIDIA CMP 40HX\" = Section001, PCI\\VEN_10DE&DEV_1F0B&SUBSYS_88041043")]
        [InlineData("\"NVIDIA CMP 40HX\" = Section001, PCI\\VEN_10DE&DEV_1F0B ; trailing comment")]
        [InlineData("%CMP40HX% = Section001, pci\\ven_10de&dev_1f0b")]
        public void HasInstallEntry_RealModelLines_AreAccepted(string modelLine)
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build(modelLine), "a.inf");
                Assert.True(InfFile.HasInstallEntry(inf, HwId));
            }
        }

        [Theory]
        [InlineData("; \"NVIDIA CMP 40HX\" = Section001, PCI\\VEN_10DE&DEV_1F0B")]
        [InlineData("\"Other\" = Section001, PCI\\VEN_10DE&DEV_1F0B2")]
        [InlineData("\"Other\" = Section001, PCI\\VEN_10DE&DEV_2184")]
        public void HasInstallEntry_NonEntries_AreRejected(string modelLine)
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build(modelLine), "a.inf");
                Assert.False(InfFile.HasInstallEntry(inf, HwId));
            }
        }

        [Fact]
        public void HasInstallEntry_OutsideAnNtamd64Section_IsRejected()
        {
            using (var dir = new TempDir())
            {
                string x86 = dir.Write(SampleInf.BuildWith(SampleInf.DefaultDriverVer, SampleInf.DisplayClass,
                    "NVIDIA_Devices.NTx86", SampleInf.Cmp40HxModelLine), "x86.inf");
                Assert.False(InfFile.HasInstallEntry(x86, HwId));

                // The ID is also written in [Strings], which must not count.
                string strings = dir.Write(SampleInf.Build("\"Other\" = Section001, PCI\\VEN_10DE&DEV_2184")
                    + "\r\nCmpId = \"x\", PCI\\VEN_10DE&DEV_1F0B", "strings.inf");
                Assert.False(InfFile.HasInstallEntry(strings, HwId));
            }
        }

        [Fact]
        public void HasInstallEntry_MissingFile_IsFalse()
        {
            Assert.False(InfFile.HasInstallEntry(@"C:\does\not\exist.inf", HwId));
            Assert.False(InfFile.HasInstallEntry(null, HwId));
        }

        [Fact]
        public void ContainsText_IsCaseInsensitiveAndIgnoresBlank()
        {
            using (var dir = new TempDir())
            {
                string inf = dir.Write(SampleInf.Build("\"NVIDIA GeForce GTX 1660 SUPER\" = S, PCI\\VEN_10DE&DEV_21C4"), "a.inf");
                Assert.True(InfFile.ContainsText(inf, "nvidia geforce gtx 1660 super"));
                Assert.False(InfFile.ContainsText(inf, "RTX 4090"));
                Assert.False(InfFile.ContainsText(inf, ""));
                Assert.False(InfFile.ContainsText(inf, null));
            }
        }
    }

    public class DriverVersionsTests
    {
        [Theory]
        [InlineData("10/19/2026 32.0.16.2101", "32.0.16.2101")]
        [InlineData("32.0.16.2101", "32.0.16.2101")]
        [InlineData("27.21.14.6089  ", "27.21.14.6089")]
        [InlineData("abc", "abc")]
        [InlineData("  abc  ", "abc")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void NormalizeForComparison(string input, string expected)
        {
            Assert.Equal(expected, DriverVersions.NormalizeForComparison(input));
        }

        [Fact]
        public void AreSame_RequiresBothNonEmpty()
        {
            Assert.True(DriverVersions.AreSame("10/19/2026 32.0.16.2101", "32.0.16.2101"));
            Assert.False(DriverVersions.AreSame("", ""));
            Assert.False(DriverVersions.AreSame("32.0.16.2101", ""));
            Assert.False(DriverVersions.AreSame("32.0.16.2101", "27.21.14.6089"));
        }
    }
}
