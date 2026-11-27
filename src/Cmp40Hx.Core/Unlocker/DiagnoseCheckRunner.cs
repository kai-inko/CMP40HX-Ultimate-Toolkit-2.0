using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>What one run of 40HXCheck.exe left behind.</summary>
    public sealed class DiagnoseCheckResult
    {
        public int ExitCode { get; set; }

        /// <summary>False when diagnose.txt is missing, empty, or was last written before the run started.</summary>
        public bool ReportIsFresh { get; set; }

        public string ReportPath { get; set; }
        public string RawReport { get; set; }
        public DiagnoseReport Report { get; set; }
    }

    /// <summary>
    /// Starts 40HXCheck.exe hidden, waits for it, and reads the diagnose.txt it writes. Blocking: call it from a worker thread.
    /// The program's own command line and exit codes are not verified; the report file is the only thing relied on.
    /// </summary>
    public sealed class DiagnoseCheckRunner
    {
        public const int TimeoutMilliseconds = 600000;

        private readonly UnlockerLocations _locations;
        private readonly string _reportPath;
        private readonly ILog _log;
        private readonly Action<int> _closeDialogs;

        /// <param name="closeDialogs">Optional: called with the process id every 50 ms while the checker runs. Must not block; it dismisses the message box the checker waits on.</param>
        public DiagnoseCheckRunner(UnlockerLocations locations, string localAppData, ILog log, Action<int> closeDialogs = null)
        {
            _closeDialogs = closeDialogs;
            if (locations == null) throw new ArgumentNullException("locations");
            if (string.IsNullOrEmpty(localAppData)) throw new ArgumentException("localAppData is empty.", "localAppData");
            _locations = locations;
            _reportPath = UnlockerLocations.DiagnoseFile(localAppData);
            _log = log ?? NullLog.Instance;
        }

        public string ReportPath { get { return _reportPath; } }

        /// <exception cref="FileNotFoundException">The checker exe is missing.</exception>
        /// <exception cref="OperationCanceledException">Cancelled; the program was killed.</exception>
        /// <exception cref="TimeoutException">The program ran longer than <see cref="TimeoutMilliseconds"/>; it was killed.</exception>
        public DiagnoseCheckResult Run(CancellationToken cancel)
        {
            if (!File.Exists(_locations.CheckerExe)) throw new FileNotFoundException("Unlocker program not found.", _locations.CheckerExe);

            DateTime started = DateTime.UtcNow;
            _log.Write("Check: " + _locations.CheckerExe);
            var info = new ProcessStartInfo
            {
                FileName = _locations.CheckerExe,
                WorkingDirectory = _locations.Directory,
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            int exitCode;
            using (Process process = Process.Start(info))
            {
                int processId = process.Id;
                Stopwatch clock = Stopwatch.StartNew();
                while (true)
                {
                    CloseDialogs(processId);
                    if (process.WaitForExit(50)) break;
                    bool timedOut = clock.ElapsedMilliseconds > TimeoutMilliseconds;
                    if (!timedOut && !cancel.IsCancellationRequested) continue;

                    try { process.Kill(); }
                    catch (InvalidOperationException) { }
                    process.WaitForExit();
                    if (timedOut) throw new TimeoutException("40HXCheck.exe did not finish in " + (TimeoutMilliseconds / 1000) + " s.");
                    throw new OperationCanceledException(cancel);
                }
                exitCode = process.ExitCode;
            }
            return ReadResult(_reportPath, started, exitCode);
        }

        private void CloseDialogs(int processId)
        {
            if (_closeDialogs == null) return;
            try { _closeDialogs(processId); }
            catch (InvalidOperationException) { }
        }

        /// <summary>Reads diagnose.txt and decides whether it was written by the run that started at <paramref name="startedUtc"/>.</summary>
        public static DiagnoseCheckResult ReadResult(string reportPath, DateTime startedUtc, int exitCode)
        {
            string raw = string.Empty;
            bool fresh = false;
            try
            {
                if (File.Exists(reportPath))
                {
                    raw = File.ReadAllText(reportPath);
                    fresh = raw.Trim().Length > 0 && File.GetLastWriteTimeUtc(reportPath) >= startedUtc.AddSeconds(-2);
                }
            }
            catch (IOException) { raw = string.Empty; }
            catch (UnauthorizedAccessException) { raw = string.Empty; }

            return new DiagnoseCheckResult
            {
                ExitCode = exitCode,
                ReportIsFresh = fresh,
                ReportPath = reportPath,
                RawReport = raw,
                Report = DiagnoseReport.Parse(raw)
            };
        }
    }
}
