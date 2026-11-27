using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// The "Tải driver" workflow without UI. Port of Install-DartraidenDriver, Install-FixDriver,
    /// Update-UnlockerExe, Update-DartraidenIfNewer, Invoke-DrvPrepare and Invoke-LatestUpdate.
    /// Everything is reported through the reporter. Per-item failures inside PrepareMissing and
    /// UpdateIfNewer are caught, reported and counted; UnlockerOnly lets them propagate.
    /// </summary>
    public sealed class DriverPreparer
    {
        private static readonly Regex TagVersion = new Regex(@"(\d+(?:\.\d+)+)");

        private readonly AppPaths _paths;
        private readonly ConfigStore _configStore;
        private readonly UpdateStateStore _stateStore;
        private readonly IDownloader _downloader;
        private readonly IArchiveExtractor _extractor;
        private readonly IPrepareReporter _reporter;
        private readonly ILog _log;
        private readonly PatchMerger _merger;

        public DriverPreparer(AppPaths paths, ConfigStore configStore, UpdateStateStore stateStore,
            IDownloader downloader, IArchiveExtractor extractor, IPrepareReporter reporter, ILog log)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            if (configStore == null) throw new ArgumentNullException("configStore");
            if (stateStore == null) throw new ArgumentNullException("stateStore");
            if (downloader == null) throw new ArgumentNullException("downloader");
            if (extractor == null) throw new ArgumentNullException("extractor");
            if (reporter == null) throw new ArgumentNullException("reporter");
            _paths = paths;
            _configStore = configStore;
            _stateStore = stateStore;
            _downloader = downloader;
            _extractor = extractor;
            _reporter = reporter;
            _log = log ?? NullLog.Instance;
            _merger = new PatchMerger(extractor, reporter);
        }

        // ---------- public workflows ----------

        /// <summary>Downloads the legacy RainCandy package without extracting or applying it.</summary>
        public void DownloadRainCandy(CancellationToken ct)
        {
            const string fileId = "1mmj2VXF1_9MxKDLirrlnth3StjurDTD4";
            const string packageName = "RainCandy-460.89";
            string folder = Path.Combine(_paths.DownloadsDirectory, packageName);
            string package = _downloader.DownloadGoogleDriveFile(fileId, folder, packageName, _reporter, ct);
            ReportArchiveReady(package);
        }

        public void DownloadNvidiaOnly(bool preferNvenc, CancellationToken ct)
        {
            DartraidenRelease release = FetchDartraidenRelease(preferNvenc, ct);
            string url = ResolveNvidiaUrl(release.Tag, ct);
            DownloadArchiveOnly(url, Path.GetFileName(url), ct);
        }

        public void DownloadDartraidenPatchOnly(bool preferNvenc, CancellationToken ct)
        {
            DartraidenRelease release = FetchDartraidenRelease(preferNvenc, ct);
            DownloadArchiveOnly(release.Url, release.AssetName, ct);
        }

        public void ApplyExtractedPatch(string patchFolder, string driverFolder, CancellationToken ct)
        {
            MergeResult result = _merger.MergeExtracted(patchFolder, driverFolder, ct);
            Say(DrvMsg.OverwriteSummary, Count(result.Overwritten), Count(result.Added));
            Progress(100, DrvMsg.OverwriteSummary, Count(result.Overwritten), Count(result.Added));
        }

        public void DownloadFixOnly(CancellationToken ct)
        {
            ReportArchiveReady(_downloader.DownloadGoogleDriveFile(
                DownloadConstants.GDriveId, _paths.DownloadsDirectory, "driver-40HX", _reporter, ct));
        }

        private void DownloadArchiveOnly(string url, string name, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(_paths.DownloadsDirectory);
            string destination = Path.Combine(_paths.DownloadsDirectory, name);
            _downloader.DownloadFile(url, destination, name, _reporter, ct);
            ReportArchiveReady(destination);
        }

        private void ReportArchiveReady(string package)
        {
            Say(DrvMsg.FixDownloadedArchive, package);
            Progress(100, DrvMsg.FixDownloadedArchive, Path.GetFileName(package));
        }

        /// <summary>"Tải toàn bộ mục còn thiếu": downloads whatever of Dartraiden / 40HX / Unlocker is missing.</summary>
        public void PrepareMissing(bool preferNvenc, CancellationToken ct)
        {
            Say(DrvMsg.HeaderPrepareAll);
            AppConfig config = _configStore.Load();
            DrvStatus status = new DriverStatusService(_paths, config).Get();

            if (status.Dart != null && status.Fix != null && status.Unlocker.Ok)
            {
                Say(DrvMsg.StatusAllItemsPresent);
                Progress(100, DrvMsg.StatusAllItemsPresent);
                return;
            }

            int errors = 0;

            if (status.Dart == null)
            {
                try
                {
                    ResolvedDriver resolved = InstallDartraiden(preferNvenc, null, ct);
                    if (resolved != null) AssignToProfile(config, "Work", resolved);
                    else errors++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    errors++;
                    ReportError(DrvMsg.DartraidenError, ex);
                }
            }
            else
            {
                Say(DrvMsg.DartraidenAlreadyExists);
            }

            if (status.Fix == null)
            {
                try
                {
                    ResolvedDriver resolved = InstallFixDriver(ct);
                    if (resolved != null) AssignToProfile(config, "Game", resolved);
                    else errors++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    errors++;
                    ReportError(DrvMsg.FixError, ex);
                }
            }
            else
            {
                Say(DrvMsg.FixAlreadyExists);
            }

            if (!status.Unlocker.Ok)
            {
                try
                {
                    UpdateUnlocker(ct);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    errors++;
                    ReportError(DrvMsg.UnlockerError, ex);
                }
            }
            else
            {
                Say(DrvMsg.UnlockerAlreadyExists);
            }

            ReportFinish(errors, DrvMsg.StatusDoneOk);
        }

        /// <summary>"Tải về bản mới nhất": checks only the items that were downloaded before.</summary>
        public void UpdateIfNewer(bool preferNvenc, CancellationToken ct)
        {
            Say(DrvMsg.HeaderUpdateLatest);
            AppConfig config = _configStore.Load();
            var statusService = new DriverStatusService(_paths, config);
            DrvStatus status = statusService.Get();

            int errors = 0;
            bool anythingChecked = false;

            if (status.Dart != null || statusService.GetLocalPatchedVersion() != null)
            {
                anythingChecked = true;
                try
                {
                    UpdateDartraidenIfNewer(preferNvenc, statusService, ct);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    errors++;
                    ReportError(DrvMsg.DartraidenError, ex);
                }
            }
            else
            {
                Say(DrvMsg.DartraidenSkippedNotDownloaded);
            }

            if (status.Unlocker.Ok)
            {
                anythingChecked = true;
                try
                {
                    UpdateUnlocker(ct);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    errors++;
                    ReportError(DrvMsg.UnlockerError, ex);
                }
            }
            else
            {
                Say(DrvMsg.UnlockerSkippedNotDownloaded);
            }

            if (!anythingChecked) Progress(0, DrvMsg.StatusNoItemsToUpdate);
            else ReportFinish(errors, DrvMsg.StatusUpdateCheckedComplete);
        }

        /// <summary>"Chỉ tải Unlocker". Fatal errors propagate as exceptions.</summary>
        public void UnlockerOnly(CancellationToken ct)
        {
            Say(DrvMsg.HeaderOnlyUnlocker);
            UpdateUnlocker(ct);
            Progress(100, DrvMsg.StatusUnlockerDownloaded);
        }

        // ---------- Dartraiden ----------

        private ResolvedDriver InstallDartraiden(bool preferNvenc, DartraidenRelease release, CancellationToken ct)
        {
            Say(DrvMsg.HeaderDartraidenPrepare);
            CheckDiskSpace(DownloadConstants.DiskSpacePatchBytes);
            Directory.CreateDirectory(_paths.DownloadsDirectory);

            Progress(2, DrvMsg.DartraidenAskingGitHubLatest);
            DartraidenRelease rel = release ?? FetchDartraidenRelease(preferNvenc, ct);
            Say(DrvMsg.DartraidenLatestPatchTag, rel.Tag);
            Say(DrvMsg.DartraidenReleaseFiles, rel.AllNames);
            Say(DrvMsg.DartraidenSelectedAsset, rel.AssetName, rel.IsNvenc.ToString());
            if (preferNvenc && !rel.IsNvenc) Say(DrvMsg.DartraidenNvencNotFoundFallback);

            ct.ThrowIfCancellationRequested();
            string nvidiaUrl = ResolveNvidiaUrl(rel.Tag, ct);
            string nvidiaFile = Path.GetFileName(nvidiaUrl);
            Say(DrvMsg.NvidiaPackageUrl, nvidiaUrl);

            string nvidiaExe = Path.Combine(_paths.DownloadsDirectory, nvidiaFile);
            string target = Path.Combine(_paths.Root, Path.GetFileNameWithoutExtension(nvidiaFile));

            string setup = FindSetupExe(target);
            if (setup != null)
            {
                Say(DrvMsg.NvidiaFolderExistsUsingExisting, target);
            }
            else
            {
                if (Directory.Exists(target)) Directory.Delete(target, true);
                _downloader.DownloadFile(nvidiaUrl, nvidiaExe, nvidiaFile, _reporter, ct);
                Progress(50, DrvMsg.NvidiaUnpacking, nvidiaFile);
                Say(DrvMsg.NvidiaUnpackingTo, target);
                _extractor.Extract(nvidiaExe, target, _reporter, ct);
                setup = FindSetupExe(target);
                if (setup != null) RemoveDownload(nvidiaExe);
            }
            if (setup == null) throw new PrepareException(DrvMsg.ErrorSetupExeNotFound, target);
            string driverDir = Path.GetDirectoryName(setup);

            ct.ThrowIfCancellationRequested();
            string patchFile = Path.Combine(_paths.DownloadsDirectory, rel.AssetName);
            _downloader.DownloadFile(rel.Url, patchFile, rel.AssetName, _reporter, ct);

            string temp = NewTempDirectory("cmp40hx-patch-");
            try
            {
                Progress(70, DrvMsg.UnpackingPatch);
                _extractor.Extract(patchFile, temp, _reporter, ct);
                Progress(80, DrvMsg.OverwritingPatchFiles);
                MergeResult merged = _merger.Merge(temp, driverDir, ct);
                Say(DrvMsg.OverwriteSummary, Count(merged.Overwritten), Count(merged.Added));
                RemoveDownload(patchFile);
            }
            finally
            {
                DeleteQuietly(temp);
            }

            ResolvedDriver resolved = DriverFolderResolver.TryResolve(target);
            if (resolved == null)
            {
                Say(DrvMsg.ErrorDartraidenInfValidationFailed);
                return null;
            }
            Say(DrvMsg.StatusDartraidenFound, Path.GetFileName(resolved.Folder), resolved.Version);
            return resolved;
        }

        private void UpdateDartraidenIfNewer(bool preferNvenc, DriverStatusService statusService, CancellationToken ct)
        {
            Say(DrvMsg.HeaderDartraidenCheck);
            Progress(2, DrvMsg.DartraidenCheckingLatestPatch);

            DartraidenRelease rel = FetchDartraidenRelease(preferNvenc, ct);
            Version remote = Version.Parse(rel.Tag);
            Version local = statusService.GetLocalPatchedVersion();

            if (local != null) Say(DrvMsg.DartraidenLocalAndRemoteVersion, local.ToString(), remote.ToString());
            else Say(DrvMsg.DartraidenNoLocalVersion, remote.ToString());

            if (local != null && remote <= local)
            {
                Say(DrvMsg.DartraidenAlreadyLatest);
                return;
            }

            Say(DrvMsg.DartraidenNewPatchFound, remote.ToString());
            ResolvedDriver resolved = InstallDartraiden(preferNvenc, rel, ct);
            if (resolved == null) throw new PrepareException(DrvMsg.ErrorNewDriverFolderInvalid);

            Say(DrvMsg.DartraidenNewPatchLocation, resolved.Folder);
            Say(DrvMsg.DartraidenManualAssignNote);
        }

        private DartraidenRelease FetchDartraidenRelease(bool preferNvenc, CancellationToken ct)
        {
            Say(DrvMsg.DartraidenQueryingGitHub);
            string json = _downloader.GetString(
                "https://api.github.com/repos/" + DownloadConstants.PatchRepo + "/releases?per_page=100", ct);
            return ReleaseSelector.SelectDartraiden(json, preferNvenc, DownloadConstants.MinDriverVersion);
        }

        private string ResolveNvidiaUrl(string version, CancellationToken ct)
        {
            string url = string.Format(CultureInfo.InvariantCulture, DownloadConstants.NvidiaUrlFormat, version);
            if (!_downloader.HeadExists(url, ct))
            {
                throw new PrepareException(DrvMsg.ErrorNvidiaDownloadNotFound, version, string.Empty);
            }
            return url;
        }

        // ---------- 40HX (Google Drive) ----------

        private ResolvedDriver InstallFixDriver(CancellationToken ct)
        {
            Say(DrvMsg.HeaderFixDriverPrepare);
            CheckDiskSpace(DownloadConstants.DiskSpaceFixBytes);
            Directory.CreateDirectory(_paths.DownloadsDirectory);

            Say(DrvMsg.FixDownloading);
            string archive = _downloader.DownloadGoogleDriveFile(
                DownloadConstants.GDriveId, _paths.DownloadsDirectory, "driver-40HX", _reporter, ct);
            Say(DrvMsg.FixDownloadedArchive, archive);

            ct.ThrowIfCancellationRequested();
            string fixFolder = Path.Combine(_paths.Root, DownloadConstants.FixFolderName);
            string temp = NewTempDirectory("cmp40hx-fix-");
            try
            {
                Progress(60, DrvMsg.FixUnpacking);
                _extractor.Extract(archive, temp, _reporter, ct);

                // When the archive has exactly one top folder, drop that layer
                string root = temp;
                while (true)
                {
                    string[] entries = Directory.GetFileSystemEntries(root);
                    if (entries.Length == 1 && Directory.Exists(entries[0])) root = entries[0];
                    else break;
                }

                Progress(85, DrvMsg.FixCopyingToFolder);
                MergeResult copied = PatchMerger.CopyOverwriteTree(root, fixFolder, _reporter);
                Say(DrvMsg.FixCopyComplete, Count(copied.Overwritten), Count(copied.Added), fixFolder);
                RemoveDownload(archive);
            }
            finally
            {
                DeleteQuietly(temp);
            }

            ResolvedDriver resolved = DriverFolderResolver.TryResolve(fixFolder);
            if (resolved == null)
            {
                Say(DrvMsg.ErrorFixInfValidationFailed);
                return null;
            }
            Say(DrvMsg.StatusFixFound, Path.GetFileName(resolved.Folder), resolved.Version);
            return resolved;
        }

        // ---------- Unlocker ----------

        private void UpdateUnlocker(CancellationToken ct)
        {
            Say(DrvMsg.HeaderUnlockerCheck);
            Progress(2, DrvMsg.UnlockerCheckingLatest);

            UnlockerRelease rel = GetUnlockerRelease(ct);
            UpdateState state = _stateStore.Load();
            string localTag = state.UnlockerTag ?? string.Empty;
            Version remoteVersion = ParseTagVersion(rel.Tag);
            Version localVersion = ParseTagVersion(localTag);

            string unlockerDir = _paths.UnlockerDirectory;
            int missing = DownloadConstants.UnlockerExeNames.Count(n => !File.Exists(Path.Combine(unlockerDir, n)));
            Say(DrvMsg.UnlockerVersionStatus, localTag, rel.Tag, Count(missing));

            if (missing == 0 && localVersion != null && remoteVersion != null && remoteVersion <= localVersion)
            {
                Say(DrvMsg.UnlockerAlreadyLatest);
                return;
            }

            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(_paths.DownloadsDirectory);
            Directory.CreateDirectory(unlockerDir);
            string zip = Path.Combine(_paths.DownloadsDirectory, "CMP40HXWindowsUnlock-" + rel.Tag + ".zip");
            _downloader.DownloadFile(rel.Url, zip, DownloadConstants.UnlockerZipName, _reporter, ct);
            Say(DrvMsg.UnlockerSha256, Sha256Of(zip));

            string temp = NewTempDirectory("cmp40hx-unl-");
            string backup = Path.Combine(unlockerDir, "backup", DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
            int updated = 0;
            try
            {
                Progress(60, DrvMsg.UnlockerUnpacking);
                _extractor.Extract(zip, temp, _reporter, ct);

                foreach (string exeName in DownloadConstants.UnlockerExeNames)
                {
                    ct.ThrowIfCancellationRequested();
                    string source = Directory.EnumerateFiles(temp, exeName, SearchOption.AllDirectories).FirstOrDefault();
                    if (source == null)
                    {
                        Say(DrvMsg.UnlockerMissingFileInArchive, exeName);
                        continue;
                    }

                    string destination = Path.Combine(unlockerDir, exeName);
                    try
                    {
                        if (File.Exists(destination))
                        {
                            Directory.CreateDirectory(backup);
                            File.Copy(destination, Path.Combine(backup, exeName), true);
                        }
                        File.Copy(source, destination, true);
                        updated++;
                        Say(DrvMsg.UnlockerFileUpdated, exeName);
                    }
                    catch (IOException ex)
                    {
                        Say(DrvMsg.UnlockerWriteError, exeName, ex.Message);
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        Say(DrvMsg.UnlockerWriteError, exeName, ex.Message);
                    }
                }
            }
            finally
            {
                DeleteQuietly(temp);
            }

            int total = DownloadConstants.UnlockerExeNames.Length;
            if (updated != total) throw new PrepareException(DrvMsg.ErrorUnlockerPartialUpdate, Count(updated), Count(total));

            RemoveDownload(zip);
            if (Directory.Exists(backup)) Say(DrvMsg.UnlockerBackupCreated, backup);
            state.UnlockerTag = rel.Tag;
            _stateStore.Save(state);
            Say(DrvMsg.UnlockerUpdatedToTag, rel.Tag);
        }

        /// <summary>Latest release from GitHub; on any problem the built-in fallback release (reported, not fatal).</summary>
        private UnlockerRelease GetUnlockerRelease(CancellationToken ct)
        {
            Say(DrvMsg.UnlockerQueryingGitHub);
            try
            {
                string json = _downloader.GetString(
                    "https://api.github.com/repos/" + DownloadConstants.UnlockerRepo + "/releases/latest", ct);
                return ReleaseSelector.SelectUnlocker(json);
            }
            catch (PrepareException ex) when (ex.Code == DrvMsg.UnlockerReleaseNoZipFallback)
            {
                Say(ex.Code, ex.Args);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException) && !ct.IsCancellationRequested)
            {
                Say(DrvMsg.UnlockerGitHubQueryFailedFallback, ex.Message);
            }
            return new UnlockerRelease(DownloadConstants.FallbackUnlockerTag, DownloadConstants.FallbackUnlockerUrl);
        }

        // ---------- shared helpers ----------

        /// <summary>Set-DrvProfileConfig: fills the Work/Game profile only when it is empty or no longer valid.</summary>
        private void AssignToProfile(AppConfig config, string profile, ResolvedDriver resolved)
        {
            bool work = profile == "Work";
            string current = work ? config.WorkDirectory : config.GameDirectory;
            if (!string.IsNullOrEmpty(current) && DriverFolderResolver.TryResolve(current) != null) return;

            if (work)
            {
                config.WorkDirectory = resolved.Folder;
                config.WorkInf = resolved.InfPath;
            }
            else
            {
                config.GameDirectory = resolved.Folder;
                config.GameInf = resolved.InfPath;
            }
            _configStore.Save(config);
            Say(DrvMsg.DriverFolderAssignedToProfile, profile);
        }

        private void ReportFinish(int errors, DrvMsg okStatus)
        {
            if (errors == 0) Progress(100, okStatus);
            else Progress(-1, DrvMsg.StatusDoneWithErrors, Count(errors));
        }

        private void ReportError(DrvMsg itemCode, Exception ex)
        {
            var prepare = ex as PrepareException;
            if (prepare != null) Say(prepare.Code, prepare.Args);
            else Say(itemCode, ex.Message);
        }

        private void CheckDiskSpace(long needBytes)
        {
            DriveInfo drive;
            long free;
            try
            {
                drive = new DriveInfo(Path.GetPathRoot(_paths.Root));
                free = drive.AvailableFreeSpace;
            }
            catch (ArgumentException) { return; }   // UNC path: skip the check
            catch (IOException) { return; }

            if (free < needBytes)
            {
                throw new PrepareException(DrvMsg.ErrorDiskSpace, drive.Name, Gigabytes(free), Gigabytes(needBytes));
            }
        }

        private static string FindSetupExe(string folder)
        {
            if (!Directory.Exists(folder)) return null;

            string atRoot = Path.Combine(folder, "setup.exe");
            if (File.Exists(atRoot)) return atRoot;

            foreach (string sub in Directory.GetDirectories(folder))
            {
                string candidate = Path.Combine(sub, "setup.exe");
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private void RemoveDownload(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                File.Delete(path);
                Say(DrvMsg.DownloadedFileDeleted, Path.GetFileName(path));
            }
            catch (IOException ex) { Say(DrvMsg.DownloadedFileDeleteFailed, path, ex.Message); }
            catch (UnauthorizedAccessException ex) { Say(DrvMsg.DownloadedFileDeleteFailed, path, ex.Message); }
        }

        private static Version ParseTagVersion(string tag)
        {
            Match m = TagVersion.Match(tag ?? string.Empty);
            Version version;
            return m.Success && Version.TryParse(m.Groups[1].Value, out version) ? version : null;
        }

        private static string Sha256Of(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
            }
        }

        private static string NewTempDirectory(string prefix)
        {
            return Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
        }

        private static void DeleteQuietly(string directory)
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string Gigabytes(long bytes)
        {
            return Math.Round(bytes / 1073741824.0, 1).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private void Say(DrvMsg msg, params string[] args)
        {
            _reporter.Log(msg, args);
            _log.Write("DrvMsg." + msg + (args != null && args.Length > 0 ? " " + string.Join("|", args) : string.Empty));
        }

        private void Progress(int percent, DrvMsg status, params string[] args)
        {
            _reporter.Progress(percent, status, args);
        }
    }
}
