using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Port of Get-SevenZip, Invoke-DrvProcess and Expand-DrvArchive. Uses 7-Zip when it is installed
    /// (or in the tools folder), downloads the small 7zr.exe for 7z and SFX archives, and falls back to
    /// System.IO.Compression for plain zip files.
    /// </summary>
    public sealed class SevenZipExtractor : IArchiveExtractor
    {
        private readonly string _toolsDir;
        private readonly IDownloader _downloader;

        public SevenZipExtractor(string toolsDir, IDownloader downloader)
        {
            if (string.IsNullOrWhiteSpace(toolsDir)) throw new ArgumentException("toolsDir is empty.", "toolsDir");
            if (downloader == null) throw new ArgumentNullException("downloader");
            _toolsDir = toolsDir;
            _downloader = downloader;
        }

        public void Extract(string archivePath, string destDir, IPrepareReporter reporter, CancellationToken ct)
        {
            ArchiveKind kind = ArchiveDetector.Detect(archivePath);
            Directory.CreateDirectory(destDir);

            bool allowLite = kind == ArchiveKind.SevenZip || kind == ArchiveKind.Exe;
            string sevenZip = FindSevenZip(allowLite, reporter, ct);

            if (sevenZip != null)
            {
                int code = Run(sevenZip, "x \"" + archivePath + "\" -o\"" + destDir + "\" -y", ct);
                if (code > 1)
                {
                    throw new PrepareException(DrvMsg.Error7ZipExitCode,
                        code.ToString(CultureInfo.InvariantCulture), Path.GetFileName(archivePath));
                }
            }
            else if (kind == ArchiveKind.Zip)
            {
                ZipFile.ExtractToDirectory(archivePath, destDir);
            }
            else
            {
                throw new PrepareException(DrvMsg.Error7ZipRequired, KindName(kind));
            }
        }

        private string FindSevenZip(bool allowLite, IPrepareReporter reporter, CancellationToken ct)
        {
            string[] candidates =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip", "7z.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "7-Zip", "7z.exe"),
                Path.Combine(_toolsDir, "7z.exe")
            };
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate)) return candidate;
            }

            string onPath = FindOnPath("7z.exe");
            if (onPath != null) return onPath;
            if (!allowLite) return null;

            // 7zr.exe (the official small build) reads only 7z and SFX archives
            string lite = Path.Combine(_toolsDir, "7zr.exe");
            if (!File.Exists(lite))
            {
                Directory.CreateDirectory(_toolsDir);
                reporter.Log(DrvMsg.SevenZipDownloadingLite);
                _downloader.DownloadFile(DownloadConstants.SevenZipLiteUrl, lite, "7zr.exe", reporter, ct);
            }
            return lite;
        }

        private static string FindOnPath(string fileName)
        {
            string path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (string directory in path.Split(new[] { Path.PathSeparator }, StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    string candidate = Path.Combine(directory.Trim().Trim('"'), fileName);
                    if (File.Exists(candidate)) return candidate;
                }
                catch (ArgumentException) { }
            }
            return null;
        }

        private static int Run(string exe, string arguments, CancellationToken ct)
        {
            var info = new ProcessStartInfo(exe, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using (Process process = Process.Start(info))
            {
                while (!process.WaitForExit(100))
                {
                    if (!ct.IsCancellationRequested) continue;
                    try { process.Kill(); }
                    catch (InvalidOperationException) { }
                    ct.ThrowIfCancellationRequested();
                }
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        private static string KindName(ArchiveKind kind)
        {
            return kind == ArchiveKind.SevenZip ? "7z" : kind.ToString().ToLowerInvariant();
        }
    }
}
