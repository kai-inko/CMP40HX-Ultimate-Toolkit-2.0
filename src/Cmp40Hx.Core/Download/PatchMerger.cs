using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Port of Find-PatchRoot, Copy-OverwriteTree, Copy-PatchByName and Merge-PatchIntoDriver:
    /// overwrites files of an unpacked NVIDIA driver with the files of a Dartraiden patch.
    /// </summary>
    public sealed class PatchMerger
    {
        private const int ListedFiles = 40;
        private static readonly char[] Separators = { '\\', '/' };

        private readonly IArchiveExtractor _extractor;
        private readonly IPrepareReporter _reporter;

        public PatchMerger(IArchiveExtractor extractor, IPrepareReporter reporter)
        {
            if (extractor == null) throw new ArgumentNullException("extractor");
            if (reporter == null) throw new ArgumentNullException("reporter");
            _extractor = extractor;
            _reporter = reporter;
        }

        /// <exception cref="PrepareException">The patch is empty, or no file of it matches the driver.</exception>
        public MergeResult Merge(string patchDir, string driverDir, CancellationToken ct)
        {
            return Merge(patchDir, driverDir, ct, true);
        }

        public MergeResult MergeExtracted(string patchDir, string driverDir, CancellationToken ct)
        {
            patchDir = FullDirectoryPath(patchDir);
            driverDir = FullDirectoryPath(driverDir);
            if (patchDir.StartsWith(driverDir, StringComparison.OrdinalIgnoreCase)
                || driverDir.StartsWith(patchDir, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Hãy chọn hai thư mục riêng biệt, không nằm bên trong nhau.");

            CheckTree(patchDir, ct);
            CheckTree(driverDir, ct);
            string display = Path.Combine(driverDir, "Display.Driver");
            if (!File.Exists(Path.Combine(driverDir, "setup.exe")) || !Directory.Exists(display)
                || !Directory.EnumerateFiles(display, "*.inf").Any())
                throw new IOException("Hãy chọn thư mục gốc của bộ cài NVIDIA đã giải nén (có setup.exe và Display.Driver).");

            return Merge(patchDir, driverDir, ct, false);
        }

        private static string FullDirectoryPath(string path)
        {
            return Path.GetFullPath(path).TrimEnd(Separators) + Path.DirectorySeparatorChar;
        }

        private static void CheckTree(string path, CancellationToken ct)
        {
            for (var directory = new DirectoryInfo(path); directory != null; directory = directory.Parent)
                RejectLink(directory);

            var pending = new Stack<DirectoryInfo>();
            pending.Push(new DirectoryInfo(path));
            while (pending.Count > 0)
            {
                foreach (FileSystemInfo entry in pending.Pop().EnumerateFileSystemInfos())
                {
                    ct.ThrowIfCancellationRequested();
                    RejectLink(entry);
                    if (entry is DirectoryInfo directory) pending.Push(directory);
                }
            }
        }

        private static void RejectLink(FileSystemInfo entry)
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Không hỗ trợ liên kết hoặc junction: " + entry.FullName);
        }

        private MergeResult Merge(string patchDir, string driverDir, CancellationToken ct, bool unpackNested)
        {
            ct.ThrowIfCancellationRequested();
            List<string> files = ListFiles(patchDir);

            // A patch that contains only nested archives: unpack those too
            List<string> inner = files.Where(IsArchiveFile).ToList();
            if (files.Count > 0 && inner.Count == files.Count)
            {
                if (!unpackNested) throw new IOException("Hãy giải nén toàn bộ patch trước khi áp dụng.");
                int index = 0;
                foreach (string archive in inner)
                {
                    index++;
                    ct.ThrowIfCancellationRequested();
                    _reporter.Log(DrvMsg.UnpackingNestedArchive, Path.GetFileName(archive));
                    _extractor.Extract(archive, Path.Combine(patchDir, "inner" + index.ToString(CultureInfo.InvariantCulture)), _reporter, ct);
                    File.Delete(archive);
                }
                files = ListFiles(patchDir);
            }

            _reporter.Log(DrvMsg.PatchFileCount, files.Count.ToString(CultureInfo.InvariantCulture));
            foreach (string file in files.Take(ListedFiles))
            {
                _reporter.Log(DrvMsg.PatchFileListEntry, Relative(patchDir, file));
            }
            if (files.Count > ListedFiles)
            {
                _reporter.Log(DrvMsg.PatchFileListMore, (files.Count - ListedFiles).ToString(CultureInfo.InvariantCulture));
            }
            if (files.Count == 0) throw new PrepareException(DrvMsg.ErrorEmptyPatchFolder);

            // Way 1: match by relative path
            string root;
            int overlap = FindPatchRoot(patchDir, driverDir, ct, out root);
            if (overlap > 0)
            {
                _reporter.Log(DrvMsg.PathMatchingRoot, root, overlap.ToString(CultureInfo.InvariantCulture));
                return CopyOverwriteTree(root, driverDir, _reporter, unpackNested ? CancellationToken.None : ct);
            }

            // Way 2: match by file name
            _reporter.Log(DrvMsg.FileNameMatchingFallback);
            MergeResult result = CopyPatchByName(patchDir, driverDir, ct);
            if (result.Overwritten == 0) throw new PrepareException(DrvMsg.ErrorPatchNoFileNameMatch);
            return result;
        }

        /// <summary>Copies every file of <paramref name="from"/> into <paramref name="to"/>, keeping relative paths.</summary>
        public static MergeResult CopyOverwriteTree(string from, string to, IPrepareReporter reporter)
        {
            return CopyOverwriteTree(from, to, reporter, CancellationToken.None);
        }

        private static MergeResult CopyOverwriteTree(string from, string to, IPrepareReporter reporter, CancellationToken ct)
        {
            int added = 0, overwritten = 0;
            foreach (string file in ListFiles(from))
            {
                ct.ThrowIfCancellationRequested();
                string relative = Relative(from, file);
                string destination = Path.Combine(to, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));

                bool existing = File.Exists(destination);
                File.Copy(file, destination, true);
                if (existing)
                {
                    overwritten++;
                    reporter.Log(DrvMsg.FileOverwritten, relative);
                }
                else
                {
                    added++;
                    reporter.Log(DrvMsg.FileAdded, relative);
                }
            }
            return new MergeResult(added, overwritten);
        }

        /// <summary>
        /// The folder inside the patch whose relative paths overlap most with the driver folder.
        /// Returns the overlap count (0 = nothing matches); the first folder wins a tie.
        /// </summary>
        private static int FindPatchRoot(string patchDir, string driverDir, CancellationToken ct, out string root)
        {
            var dirs = new List<string> { patchDir };
            dirs.AddRange(Directory.EnumerateDirectories(patchDir, "*", SearchOption.AllDirectories));

            root = string.Empty;
            int bestScore = 0;
            foreach (string dir in dirs)
            {
                ct.ThrowIfCancellationRequested();
                int score = 0;
                foreach (string file in ListFiles(dir))
                {
                    if (File.Exists(Path.Combine(driverDir, Relative(dir, file)))) score++;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    root = dir;
                }
            }
            return bestScore;
        }

        /// <summary>
        /// Overwrites by file name: each patch file replaces the same-named file in the driver. When the
        /// name occurs several times, the one whose path ends most like the patch path wins (a tie overwrites all).
        /// </summary>
        private MergeResult CopyPatchByName(string patchDir, string driverDir, CancellationToken ct)
        {
            var index = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in ListFiles(driverDir))
            {
                string name = Path.GetFileName(file);
                List<string> list;
                if (!index.TryGetValue(name, out list))
                {
                    list = new List<string>();
                    index[name] = list;
                }
                list.Add(file);
            }

            int overwritten = 0;
            foreach (string patchFile in ListFiles(patchDir))
            {
                ct.ThrowIfCancellationRequested();
                string name = Path.GetFileName(patchFile);
                List<string> candidates;
                if (!index.TryGetValue(name, out candidates))
                {
                    _reporter.Log(DrvMsg.FileSkippedNotInDriver, name);
                    continue;
                }

                string[] patchParts = Relative(patchDir, patchFile).Split(Separators);
                int best = -1;
                var targets = new List<string>();
                foreach (string candidate in candidates)
                {
                    string[] parts = Relative(driverDir, candidate).Split(Separators);
                    int n = 0;
                    while (n < patchParts.Length && n < parts.Length &&
                           string.Equals(patchParts[patchParts.Length - 1 - n], parts[parts.Length - 1 - n], StringComparison.OrdinalIgnoreCase))
                    {
                        n++;
                    }
                    if (n > best)
                    {
                        best = n;
                        targets.Clear();
                        targets.Add(candidate);
                    }
                    else if (n == best)
                    {
                        targets.Add(candidate);
                    }
                }

                foreach (string target in targets)
                {
                    File.Copy(patchFile, target, true);
                    overwritten++;
                    _reporter.Log(DrvMsg.FileOverwritten, Relative(driverDir, target));
                }
            }
            return new MergeResult(0, overwritten);
        }

        private static List<string> ListFiles(string directory)
        {
            return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).ToList();
        }

        private static string Relative(string root, string path)
        {
            return path.Substring(root.Length).TrimStart(Separators);
        }

        private static bool IsArchiveFile(string path)
        {
            string extension = Path.GetExtension(path);
            return string.Equals(extension, ".zip", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".7z", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".rar", StringComparison.OrdinalIgnoreCase);
        }
    }
}
