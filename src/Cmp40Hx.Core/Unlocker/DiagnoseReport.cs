using System;
using System.Text.RegularExpressions;

namespace Cmp40Hx.Core
{
    /// <summary>The four results of a 40HXCheck run. Ported from the four cases of Show-VietnameseCheckSummary.</summary>
    public enum CheckOutcome
    {
        /// <summary>Tensor unlocked and PCIe reached Gen2.</summary>
        Success,
        /// <summary>Tensor unlocked, PCIe still at the default speed.</summary>
        Gen2NotReached,
        /// <summary>The Gen2 driver could not be loaded, so nothing could be measured.</summary>
        CannotMeasure,
        /// <summary>Tensor is still locked.</summary>
        Locked
    }

    /// <summary>The facts the check summary needs, read from diagnose.txt (the "Known limitations" part is ignored).</summary>
    public sealed class DiagnoseReport
    {
        private const string LimitationsMarker = "--- Known limitations";
        private const RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant;

        /// <summary>False when diagnose.txt was missing or empty.</summary>
        public bool HasBody { get; private set; }
        public string Stamp { get; private set; }
        public string StatusLine { get; private set; }
        public string Ss0 { get; private set; }
        public string Ss1 { get; private set; }

        /// <summary>For example "2", "5.0", "16"; all null when the PCIe line was not found.</summary>
        public string PcieGen { get; private set; }
        public string PcieSpeed { get; private set; }
        public string PcieLanes { get; private set; }
        public bool PcieMeasured { get { return PcieGen != null; } }

        /// <summary>For example "8 GB" or "256 MB"; empty when the report has no BAR1 size.</summary>
        public string Bar1 { get; private set; }

        public bool TensorOk { get; private set; }
        public bool Gen2Ok { get; private set; }
        public bool RebarOk { get; private set; }
        public bool GspOk { get; private set; }
        public bool EfiOk { get; private set; }
        public bool TaskRegistered { get; private set; }
        public bool TaskRunning { get; private set; }
        public bool DriverServiceDisabled { get; private set; }
        public bool SecureBootOff { get; private set; }
        public bool FastStartupOn { get; private set; }
        public bool AspmOn { get; private set; }
        public bool CannotMeasure { get; private set; }
        public bool DriverFileMissing { get; private set; }
        public bool DriverStartFailed { get; private set; }
        public bool Gen2ReachedBefore { get; private set; }

        public CheckOutcome Outcome
        {
            get
            {
                if (TensorOk && Gen2Ok) return CheckOutcome.Success;
                if (TensorOk) return CheckOutcome.Gen2NotReached;
                if (CannotMeasure) return CheckOutcome.CannotMeasure;
                return CheckOutcome.Locked;
            }
        }

        public static DiagnoseReport Parse(string raw)
        {
            raw = raw ?? string.Empty;
            int cut = raw.IndexOf(LimitationsMarker, StringComparison.Ordinal);
            string body = cut >= 0 ? raw.Substring(0, cut) : raw;

            var r = new DiagnoseReport
            {
                HasBody = body.Length > 0,
                Stamp = Group(raw, @"Diagnostics\s+v[\d.]+\s+([\d-]+ [\d:]+)") ?? string.Empty,
                StatusLine = Group(body, @"^\s*Unlock status\s*:\s*(.+?)\s*$") ?? string.Empty,
                Ss0 = Group(body, @"SS0=(0x[0-9A-Fa-f]+)") ?? string.Empty,
                Ss1 = Group(body, @"SS1=(0x[0-9A-Fa-f]+)") ?? string.Empty
            };

            Match pcie = Regex.Match(body, @"^\s*PCIe\s*:\s*Gen(\d)\s*\(([\d.]+)\s*GT/s\)\s*\S?\s*(\d+)", Opt);
            if (pcie.Success)
            {
                r.PcieGen = pcie.Groups[1].Value;
                r.PcieSpeed = pcie.Groups[2].Value;
                r.PcieLanes = pcie.Groups[3].Value;
            }

            string bar1 = Group(body, @"^\s*ReBAR\s*:.*?BAR1\s+(\d+\s*[MG]B)");
            r.Bar1 = bar1 == null ? string.Empty : Regex.Replace(bar1, @"\s+", " ");

            r.TensorOk = Regex.IsMatch(r.StatusLine, "^full compute", Opt)
                         || string.Equals(r.Ss0, "0x88888888", StringComparison.OrdinalIgnoreCase);
            r.Gen2Ok = Regex.IsMatch(r.StatusLine, "Gen2 reached", Opt);
            r.RebarOk = Regex.IsMatch(body, @"^\s*ReBAR\s*:\s*\S\s*enabled", Opt);
            r.GspOk = Regex.IsMatch(body, @"GSP:\s*\S\s*enabled", Opt);
            // The checker also describes an image it found by its signature state, not by its bootability.
            r.EfiOk = Regex.IsMatch(body,
                @"^[ \t]*Unlock EFI[ \t]*:[ \t]*(?:deployed|signed|unsigned|signed[ \t]+\([^\r\n]+\)[^\r\n]*|deployed but unreadable as PE:[^\r\n]*|no Authenticode signature \(unsigned image\)|PE has no data directories - no embedded signature|PE declares no certificate table - the image is unsigned)[ \t]*\r?$",
                Opt);
            r.TaskRegistered = Regex.IsMatch(body, @"^\s*Gen2 task:\s*registered", Opt);
            r.TaskRunning = Regex.IsMatch(body, @"^\s*Gen2 task:\s*registered\s*\(Running", Opt);
            r.DriverServiceDisabled = Regex.IsMatch(body, "service DISABLED", Opt);
            r.SecureBootOff = Regex.IsMatch(body, @"Secure Boot:\s*off", Opt);
            r.FastStartupOn = Regex.IsMatch(body, @"Fast Startup:\s*on", Opt);
            r.AspmOn = Regex.IsMatch(body, @"PCIe ASPM:\s*on", Opt);
            r.CannotMeasure = Regex.IsMatch(r.StatusLine, "cannot measure|driver not ready", Opt);
            r.DriverFileMissing = Regex.IsMatch(body, "System32 missing", Opt);
            r.DriverStartFailed = Regex.IsMatch(body, "start failed", Opt);
            r.Gen2ReachedBefore = Regex.IsMatch(body, "Gen2 was reached before", Opt);
            return r;
        }

        private static string Group(string text, string pattern)
        {
            Match m = Regex.Match(text, pattern, Opt);
            return m.Success ? m.Groups[1].Value : null;
        }
    }
}
