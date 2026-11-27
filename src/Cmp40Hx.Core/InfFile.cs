using System;
using System.IO;
using System.Text.RegularExpressions;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Read-only INF analysis. Never calls any driver install API.
    /// Ported from Get-InfVersion, Test-InfHasCmp40HxInstallEntry and Test-InfContainsGameModel.
    /// All patterns are case-insensitive, like PowerShell's -match.
    /// </summary>
    public static class InfFile
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly Regex SectionHeader = new Regex(@"^\s*\[([^\]]+)\]", Options);
        private static readonly Regex Ntamd64Section = new Regex(@"\.NTamd64(?:\.|$)", Options);
        private static readonly Regex ClassDisplay = new Regex(@"^\s*Class\s*=\s*Display\s*(?:;.*)?$", Options);
        private static readonly Regex DriverVerLine = new Regex(@"^\s*DriverVer\s*=\s*(.+)$", Options);
        private static readonly Regex VersionAtEnd = new Regex(@",\s*([0-9.]+)\s*$", Options);

        /// <summary>
        /// Returns the version part of the DriverVer line ("DriverVer = 10/19/2026, 32.0.16.2101" gives
        /// "32.0.16.2101"), the whole value when there is no ", version" tail, or "" when absent.
        /// </summary>
        public static string GetDriverVersion(string infPath)
        {
            if (string.IsNullOrEmpty(infPath) || !File.Exists(infPath)) return string.Empty;

            foreach (string line in File.ReadLines(infPath))
            {
                Match m = DriverVerLine.Match(line);
                if (!m.Success) continue;

                string value = m.Groups[1].Value.Trim();
                Match tail = VersionAtEnd.Match(value);
                return tail.Success ? tail.Groups[1].Value : value;
            }
            return string.Empty;
        }

        /// <summary>true when the INF has "Class = Display".</summary>
        public static bool IsDisplayClass(string infPath)
        {
            foreach (string line in File.ReadLines(infPath))
            {
                if (ClassDisplay.IsMatch(line)) return true;
            }
            return false;
        }

        /// <summary>
        /// true only for a real model line "Description = Section, PCI\VEN_xxxx&amp;DEV_xxxx" inside a
        /// [*.NTamd64*] section. Hardware IDs that appear only in comments, in [Strings] or in other
        /// sections do not count, and DEV_1F0B2 does not match DEV_1F0B.
        /// </summary>
        public static bool HasInstallEntry(string infPath, string hardwareId)
        {
            if (string.IsNullOrEmpty(infPath) || !File.Exists(infPath)) return false;

            var entry = new Regex(
                @"^\s*[^;#\[\]\r\n]+?\s*=\s*[^,;\r\n]+,\s*" + Regex.Escape(hardwareId) + @"(?=&|\s*(?:;|$))",
                Options);

            bool inModelsSection = false;
            foreach (string line in File.ReadLines(infPath))
            {
                Match header = SectionHeader.Match(line);
                if (header.Success)
                {
                    inModelsSection = Ntamd64Section.IsMatch(header.Groups[1].Value);
                    continue;
                }
                if (inModelsSection && entry.IsMatch(line)) return true;
            }
            return false;
        }

        /// <summary>true when the INF has a real install entry for the CMP 40HX (see <see cref="HasInstallEntry"/>).</summary>
        public static bool SupportsCmp40Hx(string infPath)
        {
            return HasInstallEntry(infPath, Cmp40HxConstants.HardwareId);
        }

        /// <summary>
        /// Rough check that a model name appears anywhere in the INF. When a driver is really installed,
        /// SetupAPI still validates the model, so this only catches obvious mistakes early.
        /// </summary>
        public static bool ContainsText(string infPath, string text)
        {
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrEmpty(infPath) || !File.Exists(infPath)) return false;

            foreach (string line in File.ReadLines(infPath))
            {
                if (line.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }
    }
}
