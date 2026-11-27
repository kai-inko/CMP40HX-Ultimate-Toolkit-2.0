using System;
using System.IO;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    public class CheckRunnerTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "cmp40hx-check-" + Guid.NewGuid().ToString("N"));

        public CheckRunnerTests()
        {
            Directory.CreateDirectory(_dir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_dir, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        [Fact]
        public void MissingReportIsNotFresh()
        {
            DiagnoseCheckResult result = DiagnoseCheckRunner.ReadResult(Path.Combine(_dir, "none.txt"), DateTime.UtcNow, 0);

            Assert.False(result.ReportIsFresh);
            Assert.False(result.Report.HasBody);
            Assert.Equal(string.Empty, result.RawReport);
        }

        [Fact]
        public void ReportWrittenBeforeTheRunIsNotFresh()
        {
            string path = WriteReport("Unlock status: full compute, Gen2 reached" + Environment.NewLine);
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddHours(-1));

            DiagnoseCheckResult result = DiagnoseCheckRunner.ReadResult(path, DateTime.UtcNow, 0);

            Assert.False(result.ReportIsFresh);
            Assert.True(result.Report.HasBody);
        }

        [Fact]
        public void ReportWrittenDuringTheRunIsFreshAndParsed()
        {
            DateTime started = DateTime.UtcNow.AddSeconds(-5);
            string path = WriteReport("Unlock status: full compute, Gen2 reached" + Environment.NewLine);

            DiagnoseCheckResult result = DiagnoseCheckRunner.ReadResult(path, started, 3);

            Assert.True(result.ReportIsFresh);
            Assert.Equal(3, result.ExitCode);
            Assert.Equal(CheckOutcome.Success, result.Report.Outcome);
        }

        [Fact]
        public void BlankReportIsNeverFresh()
        {
            string path = WriteReport("   " + Environment.NewLine);

            DiagnoseCheckResult result = DiagnoseCheckRunner.ReadResult(path, DateTime.UtcNow.AddMinutes(-1), 0);

            Assert.False(result.ReportIsFresh);
        }

        [Fact]
        public void Gen2RunUsesOnlyTheGen2Switch()
        {
            Assert.Equal(new[] { "-gen2" }, UnlockInstallPlan.Gen2RunArguments);
        }

        private string WriteReport(string text)
        {
            string path = Path.Combine(_dir, "diagnose.txt");
            File.WriteAllText(path, text);
            return path;
        }
    }
}
