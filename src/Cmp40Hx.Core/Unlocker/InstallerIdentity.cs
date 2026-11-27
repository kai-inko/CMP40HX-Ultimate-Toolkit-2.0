using System;
using System.IO;
using System.Security.Cryptography;

namespace Cmp40Hx.Core
{
    /// <summary>Identifies the inspected sidecar; a match is not authorization to launch it.</summary>
    public static class InstallerIdentity
    {
        public const string InspectedSha256 = "3a8103113ea7028cf5ae1bb6cc274c0d93ba2155fff0ccf4918e17141300c581";

        /// <summary>True when the sidecar on disk is exactly the build that was inspected.</summary>
        public static bool IsInspectedBuild(UnlockerLocations locations)
        {
            return string.Equals(ReadSha256(locations), InspectedSha256, StringComparison.Ordinal);
        }

        /// <returns>The actual lowercase SHA-256, or null when the sidecar is missing.</returns>
        public static string ReadSha256(UnlockerLocations locations)
        {
            try
            {
                using (var stream = File.OpenRead(locations.InstallerExe))
                using (var sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
    }
}
