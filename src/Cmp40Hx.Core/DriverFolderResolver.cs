using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Cmp40Hx.Core
{
    /// <summary>A driver package folder resolved to its single usable INF.</summary>
    public sealed class ResolvedDriver
    {
        public string Folder { get; set; }
        public string InfPath { get; set; }
        public string Version { get; set; }
    }

    /// <summary>
    /// Finds the display INF of a driver folder. Ported from Resolve-DriverFolder, Test-DrvFolder
    /// and Get-DriverFolderFromInf. Refuses to guess when several INFs qualify.
    /// </summary>
    public static class DriverFolderResolver
    {
        /// <exception cref="ToolkitException">The folder is missing, has no INF, has no usable INF, or has several.</exception>
        public static ResolvedDriver Resolve(string folderPath, ILog log = null)
        {
            ILog logger = log ?? NullLog.Instance;

            string folder = (folderPath ?? string.Empty).Trim().Trim('"');
            if (folder.Length == 0 || !Directory.Exists(folder))
            {
                throw new ToolkitException(ToolkitError.DriverFolderNotFound,
                    "Driver folder not found: " + folder, new[] { folder });
            }

            string fullFolder = new DirectoryInfo(folder).FullName;
            List<string> infFiles = Directory
                .EnumerateFiles(fullFolder, "*.inf", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".inf", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (infFiles.Count == 0)
            {
                throw new ToolkitException(ToolkitError.DriverFolderHasNoInf,
                    "Folder contains no INF file: " + fullFolder, new[] { fullFolder });
            }

            // Only display-class INFs with a real CMP 40HX install entry and a DriverVer count.
            // A hardware ID in a comment or in [Strings] does not.
            var candidates = new List<ResolvedDriver>();
            foreach (string inf in infFiles)
            {
                if (!InfFile.IsDisplayClass(inf)) continue;
                if (!InfFile.SupportsCmp40Hx(inf)) continue;
                string version = InfFile.GetDriverVersion(inf);
                if (string.IsNullOrWhiteSpace(version)) continue;
                candidates.Add(new ResolvedDriver { Folder = fullFolder, InfPath = inf, Version = version });
            }

            if (candidates.Count == 0)
            {
                throw new ToolkitException(ToolkitError.DriverFolderNoMatchingInf,
                    "No valid Display INF with an install line for " + Cmp40HxConstants.HardwareId + " in '" + fullFolder + "'.",
                    new[] { fullFolder });
            }

            if (candidates.Count > 1)
            {
                string[] items = candidates
                    .OrderBy(c => c.InfPath, StringComparer.OrdinalIgnoreCase)
                    .Select(c => c.InfPath + " (DriverVer " + c.Version + ")")
                    .ToArray();
                throw new ToolkitException(ToolkitError.DriverFolderMultipleMatches,
                    candidates.Count + " INF files in one folder support the CMP 40HX; refusing to choose one.", items);
            }

            logger.Write("Auto-selected INF in '" + fullFolder + "' -> " + candidates[0].InfPath + ", DriverVer=" + candidates[0].Version);
            return candidates[0];
        }

        /// <summary>Same as <see cref="Resolve"/> but returns null instead of throwing.</summary>
        public static ResolvedDriver TryResolve(string folderPath, ILog log = null)
        {
            if (string.IsNullOrWhiteSpace(folderPath)) return null;
            try { return Resolve(folderPath, log); }
            catch (ToolkitException) { return null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// <summary>
        /// Folder that holds the whole package for an INF: the parent of "Display.Driver" when the INF sits
        /// in a folder with that name, otherwise the INF's own folder. Empty when the path is empty.
        /// </summary>
        public static string GetFolderFromInf(string infPath)
        {
            if (string.IsNullOrEmpty(infPath)) return string.Empty;

            string parent = Path.GetDirectoryName(infPath);
            if (string.IsNullOrEmpty(parent)) return string.Empty;

            if (string.Equals(Path.GetFileName(parent), "Display.Driver", StringComparison.OrdinalIgnoreCase))
            {
                return Path.GetDirectoryName(parent) ?? string.Empty;
            }
            return parent;
        }
    }
}
