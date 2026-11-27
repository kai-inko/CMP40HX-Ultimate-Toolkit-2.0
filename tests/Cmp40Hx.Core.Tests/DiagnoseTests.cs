using System.Linq;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class DiagnoseTests
    {
        private const string Success =
            "40HX Diagnostics v2.0.2  2026-11-09 21:14:05\r\n" +
            "Unlock status: full compute (SS0=0x88888888, SS1=0x00000001), Gen2 reached\r\n" +
            "PCIe: Gen2 (5.0 GT/s) x 16\r\n" +
            "ReBAR: \u2714 enabled, BAR1 8 GB\r\n" +
            "GSP: \u2714 enabled\r\n" +
            "Unlock EFI: deployed\r\n" +
            "Gen2 task: registered (Ready)\r\n" +
            "Secure Boot: off\r\n" +
            "--- Known limitations ---\r\n" +
            "Gen2 task: registered (Running)\r\nservice DISABLED\r\n";

        [Fact]
        public void Parse_SuccessReport()
        {
            DiagnoseReport r = DiagnoseReport.Parse(Success);

            Assert.Equal(CheckOutcome.Success, r.Outcome);
            Assert.Equal("2026-11-09 21:14:05", r.Stamp);
            Assert.Equal("0x88888888", r.Ss0);
            Assert.Equal("0x00000001", r.Ss1);
            Assert.True(r.PcieMeasured);
            Assert.Equal("2", r.PcieGen);
            Assert.Equal("5.0", r.PcieSpeed);
            Assert.Equal("16", r.PcieLanes);
            Assert.Equal("8 GB", r.Bar1);
            Assert.True(r.RebarOk);
            Assert.True(r.GspOk);
            Assert.True(r.EfiOk);
            Assert.True(r.TaskRegistered);
            Assert.True(r.SecureBootOff);
        }

        [Fact]
        public void Parse_IgnoresEverythingAfterKnownLimitations()
        {
            DiagnoseReport r = DiagnoseReport.Parse(Success);

            Assert.False(r.TaskRunning);
            Assert.False(r.DriverServiceDisabled);
        }

        [Fact]
        public void Outcome_TensorUnlockedWithoutGen2()
        {
            DiagnoseReport r = DiagnoseReport.Parse(
                "Unlock status: SS0 read\r\nSS0=0x88888888\r\nPCIe: Gen1 (2.5 GT/s) x 16\r\nGen2 task: registered (Running)\r\n");

            Assert.Equal(CheckOutcome.Gen2NotReached, r.Outcome);
            Assert.True(r.TaskRunning);
            Assert.Equal("1", r.PcieGen);
        }

        [Fact]
        public void Outcome_CannotMeasureWhenDriverNotReady()
        {
            DiagnoseReport r = DiagnoseReport.Parse(
                "Unlock status: cannot measure (driver not ready)\r\nGen2 driver: System32 missing\r\nstart failed\r\nGen2 was reached before\r\n");

            Assert.Equal(CheckOutcome.CannotMeasure, r.Outcome);
            Assert.True(r.DriverFileMissing);
            Assert.True(r.DriverStartFailed);
            Assert.True(r.Gen2ReachedBefore);
        }

        [Fact]
        public void Outcome_LockedWhenTensorIsNotUnlocked()
        {
            DiagnoseReport r = DiagnoseReport.Parse(
                "Unlock status: locked\r\nSS0=0x00000000\r\nUnlock EFI: not deployed\r\nSecure Boot: on\r\nFast Startup: on\r\nPCIe ASPM: on\r\n");

            Assert.Equal(CheckOutcome.Locked, r.Outcome);
            Assert.False(r.EfiOk);
            Assert.False(r.SecureBootOff);
            Assert.True(r.FastStartupOn);
            Assert.True(r.AspmOn);
            Assert.False(r.PcieMeasured);
        }

        [Fact]
        public void Parse_EmptyOrMissingReportIsLockedWithNoFacts()
        {
            foreach (string text in new[] { null, "" })
            {
                DiagnoseReport r = DiagnoseReport.Parse(text);

                Assert.False(r.HasBody);
                Assert.False(r.EfiOk);
                Assert.Equal(CheckOutcome.Locked, r.Outcome);
            }
        }

        [Fact]
        public void Parse_Bar1KeepsOneSpaceBetweenNumberAndUnit()
        {
            Assert.Equal("256 MB", DiagnoseReport.Parse("ReBAR: x enabled BAR1 256   MB\r\n").Bar1);
        }

        [Theory]
        [InlineData("Unlock status: locked\r\n", false)]
        [InlineData("Unlock EFI: unknown\r\n", false)]
        [InlineData("Unlock EFI: unreadable (cannot mount the ESP - administrator rights required)\r\n", false)]
        [InlineData("PCIe: unavailable\r\n--- Known limitations ---\r\nUnlock EFI: deployed\r\n", false)]
        [InlineData("Unlock EFI: no Authenticode signature (unsigned image)\r\n", true)]
        [InlineData("Unlock EFI: signed (CN=Example)\n", true)]
        [InlineData("Unlock EFI: deployed but unreadable as PE: invalid header\r\n", true)]
        public void Parse_EfiOkRequiresEvidenceThatTheImageWasFound(string text, bool expected)
        {
            Assert.Equal(expected, DiagnoseReport.Parse(text).EfiOk);
        }

        [Fact]
        public void Parse_HandlesSavedCheckerTextFormat()
        {
            var report = DiagnoseReport.Parse(
                "  CMP 40HX Unlock Diagnostics  v2.0.2   2026-01-01 00:00:00\r\n" +
                "  Unlock status : full compute + Gen2 reached\r\n" +
                "  Compute  : \u2713 full (SS0=0x88888888 SS1=0x00000008)\r\n" +
                "  PCIe     : Gen2 (5.0 GT/s) \u00d78\r\n" +
                "  ReBAR    : \u2713 enabled (BAR1 8 GB)\r\n" +
                "Unlock EFI: no Authenticode signature (unsigned image)\r\n" +
                "--- Known limitations / potential issues (v2.0.2, not fully covered by the community) ---\r\n" +
                "Gen2 task: registered (Running)\r\n");

            Assert.Equal(CheckOutcome.Success, report.Outcome);
            Assert.Equal("2026-01-01 00:00:00", report.Stamp);
            Assert.Equal("8", report.PcieLanes);
            Assert.Equal("8 GB", report.Bar1);
            Assert.True(report.EfiOk);
            Assert.False(report.TaskRegistered);
        }

        // ---- install plan ----

        [Fact]
        public void Plan_RunsStepsInTheFixedOrderAndSkipsDriversAndEfi()
        {
            var steps = UnlockInstallPlan.Build(UnlockSelection.Defaults());

            Assert.Equal(new[]
            {
                UnlockStep.EnableGsp, UnlockStep.UnlockRebar, UnlockStep.RegisterGen2Autostart,
                UnlockStep.EnableHighPerformancePlan, UnlockStep.DisableDefenderRealtime
            }, steps.ToArray());
        }

        [Fact]
        public void Selection_AnyAndNeedsFullInstall()
        {
            Assert.False(new UnlockSelection().Any);
            Assert.True(new UnlockSelection { Efi = true }.Any);
            Assert.True(new UnlockSelection { Efi = true }.NeedsFullInstall);
            Assert.True(new UnlockSelection { Drivers = true }.NeedsFullInstall);
            Assert.False(new UnlockSelection { Gsp = true }.NeedsFullInstall);
        }

        [Fact]
        public void Plan_InstallerArgumentsOnlyForInstallerSteps()
        {
            Assert.Equal(new[] { "-gspensure", "-y" }, UnlockInstallPlan.InstallerArguments(UnlockStep.EnableGsp));
            Assert.Equal(new[] { "-rebar", "-y" }, UnlockInstallPlan.InstallerArguments(UnlockStep.UnlockRebar));
            Assert.Equal(new[] { "-task", "-y" }, UnlockInstallPlan.InstallerArguments(UnlockStep.RegisterGen2Autostart));
            Assert.Null(UnlockInstallPlan.InstallerArguments(UnlockStep.DisableDefenderRealtime));
            Assert.Empty(UnlockInstallPlan.Build(new UnlockSelection { Efi = true, Drivers = true }));
        }
    }
}
