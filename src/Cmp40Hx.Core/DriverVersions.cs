using System;
using System.Text.RegularExpressions;

namespace Cmp40Hx.Core
{
    public static class DriverVersions
    {
        private static readonly Regex DottedAtEnd = new Regex(@"([0-9]+(?:\.[0-9]+){2,})\s*$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Reduces a driver version to the dotted part used for comparison: "10/19/2026 32.0.16.2101" and
        /// "32.0.16.2101" both give "32.0.16.2101". Text without a dotted version is returned trimmed.
        /// Port of Convert-DriverVersionForComparison.
        /// </summary>
        public static string NormalizeForComparison(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            Match m = DottedAtEnd.Match(value);
            return m.Success ? m.Groups[1].Value : value.Trim();
        }

        /// <summary>Case-insensitive equality of two normalized, non-empty versions.</summary>
        public static bool AreSame(string a, string b)
        {
            string x = NormalizeForComparison(a);
            string y = NormalizeForComparison(b);
            return x.Length > 0 && y.Length > 0 && string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
        }
    }
}
