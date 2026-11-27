using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Port of Get-DrvStatus, Get-LocalPatchedVersion and Get-UnlockerStatus: what is already on disk.
    /// </summary>
    public sealed class DriverStatusService
    {
        private static readonly Regex DartFolderName = new Regex(@"^\d{3}\.\d+-desktop-.*win", RegexOptions.IgnoreCase);
        private static readonly Regex FolderVersion = new Regex(@"^(\d{3}\.\d+)-");

        private readonly AppPaths _paths;
        private readonly AppConfig _config;

        public DriverStatusService(AppPaths paths, AppConfig config)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            if (config == null) throw new ArgumentNullException("config");
            _paths = paths;
            _config = config;
        }

        public DrvStatus Get()
        {
            var dartCandidates = new List<string>();
            if (!string.IsNullOrEmpty(_config.WorkDirectory)) dartCandidates.Add(_config.WorkDirectory);
            dartCandidates.AddRange(DartFolders());

            var fixCandidates = new List<string> { Path.Combine(_paths.Root, DownloadConstants.FixFolderName) };
            if (!string.IsNullOrEmpty(_config.GameDirectory)) fixCandidates.Add(_config.GameDirectory);

            return new DrvStatus(FirstResolved(dartCandidates), FirstResolved(fixCandidates), GetUnlockerStatus());
        }

        /// <summary>Highest version among the "NNN.NN-desktop-...win..." folders that hold a valid patched INF, or null.</summary>
        public Version GetLocalPatchedVersion()
        {
            Version best = null;
            foreach (string folder in DartFolders())
            {
                Match m = FolderVersion.Match(Path.GetFileName(folder));
                if (!m.Success) continue;

                Version version;
                if (!Version.TryParse(m.Groups[1].Value, out version)) continue;
                if (best != null && version <= best) continue;
                if (DriverFolderResolver.TryResolve(folder) != null) best = version;
            }
            return best;
        }

        public UnlockerStatus GetUnlockerStatus()
        {
            List<string> missing = DownloadConstants.UnlockerExeNames
                .Where(n => !File.Exists(Path.Combine(_paths.UnlockerDirectory, n)))
                .ToList();
            string tag = new UpdateStateStore(_paths.UpdateStateFile).Load().UnlockerTag ?? string.Empty;
            return new UnlockerStatus(missing.Count == 0, missing, tag);
        }

        /// <summary>Finds the nearest strictly older downloaded Work package without installing it.</summary>
        public ResolvedDriver FindPreviousWorkPackage()
        {
            var packages = DartFolders()
                .Select(folder => DriverFolderResolver.TryResolve(folder))
                .Where(package => package != null)
                .Select(package => new { Package = package, Version = ParseDriverVersion(package.Version) })
                .Where(item => item.Version != null)
                .OrderByDescending(item => item.Version)
                .ThenBy(item => item.Package.Folder, StringComparer.OrdinalIgnoreCase)
                .ToList();
            bool hasWorkInf = !string.IsNullOrWhiteSpace(_config.WorkInf);
            Version version = hasWorkInf
                ? ParseDriverVersion(InfFile.GetDriverVersion(_config.WorkInf)) ?? ParseDriverVersion(_config.WorkVersion)
                : ParseDriverVersion(DriverFolderResolver.TryResolve(_config.WorkDirectory)?.Version)
                    ?? packages.Select(item => item.Version).FirstOrDefault();
            return version == null ? null : packages.Where(item => item.Version < version)
                .Select(item => item.Package).FirstOrDefault();
        }

        private static Version ParseDriverVersion(string text)
        {
            Version version;
            return Version.TryParse(text, out version) ? version : null;
        }

        private IEnumerable<string> DartFolders()
        {
            if (!Directory.Exists(_paths.Root)) return new string[0];
            return Directory.EnumerateDirectories(_paths.Root)
                .Where(d => DartFolderName.IsMatch(Path.GetFileName(d)))
                .ToList();
        }

        private static ResolvedDriver FirstResolved(IEnumerable<string> candidates)
        {
            foreach (string candidate in candidates)
            {
                ResolvedDriver resolved = DriverFolderResolver.TryResolve(candidate);
                if (resolved != null) return resolved;
            }
            return null;
        }
    }
}
