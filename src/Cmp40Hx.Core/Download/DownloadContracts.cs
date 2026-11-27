// Download Module Architecture Contracts:
// ArchiveDetector.Detect(string path) : ArchiveKind
// SevenZipExtractor : IArchiveExtractor (ctor (string toolsDir, IDownloader downloader); finds 7z.exe in Program Files / Program Files (x86) / toolsDir / PATH; for 7z and exe archives downloads 7zr.exe into toolsDir when no 7-Zip; zip falls back to System.IO.Compression when no 7-Zip; exit code > 1 is an error)
// HttpDownloader : IDownloader (TLS 1.2, HttpWebRequest, 250 ms progress throttle, Google Drive confirm-page flow with up to 3 tries)
// ReleaseSelector.SelectDartraiden(string releasesJson, bool preferNvenc, Version min) : DartraidenRelease and ReleaseSelector.SelectUnlocker(string latestJson) : UnlockerRelease (pure functions)
// PatchMerger(IArchiveExtractor extractor, IPrepareReporter reporter) with MergeResult Merge(string patchDir, string driverDir, CancellationToken ct) and static MergeResult CopyOverwriteTree(string from, string to, IPrepareReporter reporter)
// DriverStatusService(AppPaths paths, AppConfig config) with DrvStatus Get() and Version GetLocalPatchedVersion()
// DriverPreparer(AppPaths paths, ConfigStore configStore, UpdateStateStore stateStore, IDownloader downloader, IArchiveExtractor extractor, IPrepareReporter reporter, ILog log) with void PrepareMissing(bool preferNvenc, CancellationToken ct), void UpdateIfNewer(bool preferNvenc, CancellationToken ct), void UnlockerOnly(CancellationToken ct); each reports through the reporter and throws PrepareException for fatal errors; per-item failures inside PrepareMissing/UpdateIfNewer are caught, reported as DrvMsg error lines and counted; the method returns normally and the final counts are reported through Progress(100 or -1, DrvMsg.DoneOk / DrvMsg.DoneWithErrors, errors).

using System;
using System.Collections.Generic;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Log, status, and error message codes for driver download and preparation tasks.
    /// </summary>
    public enum DrvMsg
    {
        /// <summary>args: none</summary>
        TabReady,

        /// <summary>args: none</summary>
        HeaderPrepareAll,

        /// <summary>args: none</summary>
        HeaderUpdateLatest,

        /// <summary>args: none</summary>
        HeaderOnlyUnlocker,

        /// <summary>args: none</summary>
        HeaderDartraidenPrepare,

        /// <summary>args: none</summary>
        HeaderFixDriverPrepare,

        /// <summary>args: none</summary>
        HeaderDartraidenCheck,

        /// <summary>args: none</summary>
        HeaderUnlockerCheck,

        /// <summary>args: {0}=folderName, {1}=driverVersion</summary>
        StatusDartraidenFound,

        /// <summary>args: none</summary>
        StatusDartraidenMissing,

        /// <summary>args: {0}=folderName, {1}=driverVersion</summary>
        StatusFixFound,

        /// <summary>args: none</summary>
        StatusFixMissing,

        /// <summary>args: {0}=tagSuffix</summary>
        StatusUnlockerOk,

        /// <summary>args: {0}=missingFilesList</summary>
        StatusUnlockerMissing,

        /// <summary>args: none</summary>
        StatusAllItemsPresent,

        /// <summary>args: none</summary>
        StatusNoItemsToUpdate,

        /// <summary>args: none</summary>
        StatusDoneOk,

        /// <summary>args: {0}=errorCount</summary>
        StatusDoneWithErrors,

        /// <summary>args: none</summary>
        StatusUpdateCheckedComplete,

        /// <summary>args: none</summary>
        StatusUnlockerDownloaded,

        /// <summary>args: none</summary>
        StatusReady,

        /// <summary>args: none</summary>
        DartraidenQueryingGitHub,

        /// <summary>args: none</summary>
        DartraidenCheckingLatestPatch,

        /// <summary>args: none</summary>
        DartraidenAskingGitHubLatest,

        /// <summary>args: {0}=tag</summary>
        DartraidenLatestPatchTag,

        /// <summary>args: {0}=allNames</summary>
        DartraidenReleaseFiles,

        /// <summary>args: {0}=assetName, {1}=isNvencString</summary>
        DartraidenSelectedAsset,

        /// <summary>args: none</summary>
        DartraidenNvencNotFoundFallback,

        /// <summary>args: {0}=localVersion, {1}=remoteVersion</summary>
        DartraidenLocalAndRemoteVersion,

        /// <summary>args: {0}=remoteVersion</summary>
        DartraidenNoLocalVersion,

        /// <summary>args: none</summary>
        DartraidenAlreadyLatest,

        /// <summary>args: {0}=remoteVersion</summary>
        DartraidenNewPatchFound,

        /// <summary>args: none</summary>
        DartraidenAlreadyExists,

        /// <summary>args: none</summary>
        DartraidenSkippedNotDownloaded,

        /// <summary>args: {0}=folderPath</summary>
        DartraidenNewPatchLocation,

        /// <summary>args: none</summary>
        DartraidenManualAssignNote,

        /// <summary>args: {0}=errorMessage</summary>
        DartraidenError,

        /// <summary>args: {0}=url</summary>
        NvidiaPackageUrl,

        /// <summary>args: {0}=targetFolder</summary>
        NvidiaFolderExistsUsingExisting,

        /// <summary>args: {0}=nvFile</summary>
        NvidiaUnpacking,

        /// <summary>args: {0}=targetFolder</summary>
        NvidiaUnpackingTo,

        /// <summary>args: none</summary>
        FixDownloading,

        /// <summary>args: none</summary>
        FixAlreadyExists,

        /// <summary>args: {0}=archivePath</summary>
        FixDownloadedArchive,

        /// <summary>args: none</summary>
        FixUnpacking,

        /// <summary>args: none</summary>
        FixCopyingToFolder,

        /// <summary>args: {0}=overwritten, {1}=added, {2}=destFolder</summary>
        FixCopyComplete,

        /// <summary>args: {0}=errorMessage</summary>
        FixError,

        /// <summary>args: none</summary>
        UnlockerQueryingGitHub,

        /// <summary>args: none</summary>
        UnlockerCheckingLatest,

        /// <summary>args: none</summary>
        UnlockerAlreadyExists,

        /// <summary>args: none</summary>
        UnlockerSkippedNotDownloaded,

        /// <summary>args: {0}=localTag, {1}=remoteTag, {2}=missingCount</summary>
        UnlockerVersionStatus,

        /// <summary>args: none</summary>
        UnlockerAlreadyLatest,

        /// <summary>args: none</summary>
        UnlockerUnpacking,

        /// <summary>args: {0}=exeName</summary>
        UnlockerFileUpdated,

        /// <summary>args: {0}=exeName</summary>
        UnlockerMissingFileInArchive,

        /// <summary>args: {0}=exeName, {1}=errorMessage</summary>
        UnlockerWriteError,

        /// <summary>args: {0}=backupPath</summary>
        UnlockerBackupCreated,

        /// <summary>args: {0}=tag</summary>
        UnlockerUpdatedToTag,

        /// <summary>args: {0}=sha256Hash</summary>
        UnlockerSha256,

        /// <summary>args: {0}=errorMessage</summary>
        UnlockerError,

        /// <summary>args: {0}=tag</summary>
        UnlockerReleaseNoZipFallback,

        /// <summary>args: {0}=errorMessage</summary>
        UnlockerGitHubQueryFailedFallback,

        /// <summary>args: {0}=label, {1}=downloadedMb, {2}=totalMb</summary>
        DownloadingLabel,

        /// <summary>args: {0}=label, {1}=downloadedMb</summary>
        DownloadingLabelIndeterminate,

        /// <summary>args: {0}=label</summary>
        FileAlreadyInDownloadsSkipping,

        /// <summary>args: none</summary>
        SevenZipDownloadingLite,

        /// <summary>args: none</summary>
        UnpackingPatch,

        /// <summary>args: none</summary>
        OverwritingPatchFiles,

        /// <summary>args: {0}=archiveName</summary>
        UnpackingNestedArchive,

        /// <summary>args: {0}=fileCount</summary>
        PatchFileCount,

        /// <summary>args: {0}=relativePath</summary>
        PatchFileListEntry,

        /// <summary>args: {0}=moreCount</summary>
        PatchFileListMore,

        /// <summary>args: {0}=rootPath, {1}=overlapCount</summary>
        PathMatchingRoot,

        /// <summary>args: none</summary>
        FileNameMatchingFallback,

        /// <summary>args: {0}=overwritten, {1}=added</summary>
        OverwriteSummary,

        /// <summary>args: {0}=relativePath</summary>
        FileOverwritten,

        /// <summary>args: {0}=relativePath</summary>
        FileAdded,

        /// <summary>args: {0}=fileName</summary>
        FileSkippedNotInDriver,

        /// <summary>args: {0}=profileName</summary>
        DriverFolderAssignedToProfile,

        /// <summary>args: {0}=fileName</summary>
        DownloadedFileDeleted,

        /// <summary>args: {0}=filePath, {1}=errorMessage</summary>
        DownloadedFileDeleteFailed,

        /// <summary>args: {0}=driveName, {1}=freeGb, {2}=needGb</summary>
        ErrorDiskSpace,

        /// <summary>args: {0}=driverVersion, {1}=errorMessage</summary>
        ErrorNvidiaDownloadNotFound,

        /// <summary>args: none</summary>
        ErrorGoogleDriveDirectDownloadFailed,

        /// <summary>args: none</summary>
        ErrorGoogleDriveConfirmLoop,

        /// <summary>args: {0}=exitCode, {1}=archiveName</summary>
        Error7ZipExitCode,

        /// <summary>args: {0}=archiveKind</summary>
        Error7ZipRequired,

        /// <summary>args: {0}=minVersion</summary>
        ErrorDartraidenNoReleaseFound,

        /// <summary>args: {0}=tag</summary>
        ErrorDartraidenReleaseNoAssets,

        /// <summary>args: {0}=targetFolder</summary>
        ErrorSetupExeNotFound,

        /// <summary>args: none</summary>
        ErrorEmptyPatchFolder,

        /// <summary>args: none</summary>
        ErrorPatchNoFileNameMatch,

        /// <summary>args: none</summary>
        ErrorDartraidenInfValidationFailed,

        /// <summary>args: none</summary>
        ErrorFixInfValidationFailed,

        /// <summary>args: {0}=updatedCount, {1}=totalCount</summary>
        ErrorUnlockerPartialUpdate,

        /// <summary>args: none</summary>
        ErrorNewDriverFolderInvalid,

        /// <summary>args: {0}=rawMessage</summary>
        Error
    }

    /// <summary>
    /// Reporter interface for logging progress and status during driver preparation.
    /// </summary>
    public interface IPrepareReporter
    {
        void Log(DrvMsg msg, params string[] args);
        void Progress(int percent, DrvMsg status, params string[] args);
    }

    /// <summary>
    /// Exception thrown for fatal errors during driver download or preparation.
    /// </summary>
    public class PrepareException : Exception
    {
        public DrvMsg Code { get; private set; }
        public string[] Args { get; private set; }

        public PrepareException(DrvMsg code, params string[] args)
            : base(code.ToString() + (args != null && args.Length > 0 ? ": " + string.Join(", ", args) : string.Empty))
        {
            Code = code;
            Args = args ?? new string[0];
        }

        public PrepareException(DrvMsg code, Exception innerException, params string[] args)
            : base(code.ToString() + (args != null && args.Length > 0 ? ": " + string.Join(", ", args) : string.Empty), innerException)
        {
            Code = code;
            Args = args ?? new string[0];
        }
    }

    public sealed class DartraidenRelease
    {
        public string Tag { get; set; }
        public string AssetName { get; set; }
        public string Url { get; set; }
        public bool IsNvenc { get; set; }
        public string AllNames { get; set; }

        public DartraidenRelease() { }

        public DartraidenRelease(string tag, string assetName, string url, bool isNvenc, string allNames)
        {
            Tag = tag;
            AssetName = assetName;
            Url = url;
            IsNvenc = isNvenc;
            AllNames = allNames;
        }
    }

    public sealed class UnlockerRelease
    {
        public string Tag { get; set; }
        public string Url { get; set; }

        public UnlockerRelease() { }

        public UnlockerRelease(string tag, string url)
        {
            Tag = tag;
            Url = url;
        }
    }

    public sealed class UnlockerStatus
    {
        public bool Ok { get; set; }
        public IList<string> Missing { get; set; }
        public string Tag { get; set; }

        public UnlockerStatus()
        {
            Missing = new List<string>();
        }

        public UnlockerStatus(bool ok, IList<string> missing, string tag)
        {
            Ok = ok;
            Missing = missing ?? new List<string>();
            Tag = tag;
        }
    }

    public sealed class DrvStatus
    {
        public ResolvedDriver Dart { get; set; }
        public ResolvedDriver Fix { get; set; }
        public UnlockerStatus Unlocker { get; set; }

        public DrvStatus() { }

        public DrvStatus(ResolvedDriver dart, ResolvedDriver fix, UnlockerStatus unlocker)
        {
            Dart = dart;
            Fix = fix;
            Unlocker = unlocker;
        }
    }

    public sealed class MergeResult
    {
        public int Added { get; set; }
        public int Overwritten { get; set; }

        public MergeResult() { }

        public MergeResult(int added, int overwritten)
        {
            Added = added;
            Overwritten = overwritten;
        }
    }

    public enum ArchiveKind
    {
        Unknown,
        Zip,
        SevenZip,
        Rar,
        Exe
    }

    public interface IDownloader
    {
        string GetString(string url, CancellationToken ct);
        bool HeadExists(string url, CancellationToken ct);
        void DownloadFile(string url, string path, string label, IPrepareReporter reporter, CancellationToken ct);
        string DownloadGoogleDriveFile(string fileId, string destDir, string label, IPrepareReporter reporter, CancellationToken ct);
    }

    public interface IArchiveExtractor
    {
        void Extract(string archivePath, string destDir, IPrepareReporter reporter, CancellationToken ct);
    }

    public static class DownloadConstants
    {
        public const string GDriveId = "1Fb1f0PYQoxH6Vz12mbQ9nNGu_m3utDLS";
        public const string PatchRepo = "dartraiden/NVIDIA-patcher";
        public static readonly Version MinDriverVersion = new Version(610, 0);
        public const string FixFolderName = "(FIX LOL) Driver 40HX";
        public const string UnlockerRepo = "Cyridd/cmpunlocker";
        public const string UnlockerZipName = "CMP40HXWindowsUnlock.zip";
        public const string FallbackUnlockerTag = "v2.0.2";
        public const string FallbackUnlockerUrl = "https://github.com/Cyridd/cmpunlocker/releases/download/v2.0.2/CMP40HXWindowsUnlock.zip";
        public static readonly string[] UnlockerExeNames = new[] { "40HXInstaller.exe", "40HXCheck.exe", "40HXUninstaller.exe" };
        public const string ToolsDirectoryName = "tools";
        public const string UserAgent = "CMP40HX-Toolkit";
        public const string NvidiaUrlFormat = "https://us.download.nvidia.com/Windows/{0}/{0}-desktop-win10-win11-64bit-international-dch-whql.exe";
        public const long DiskSpacePatchBytes = 8L * 1024 * 1024 * 1024;
        public const long DiskSpaceFixBytes = 3L * 1024 * 1024 * 1024;
        public const string SevenZipLiteUrl = "https://www.7-zip.org/a/7zr.exe";
    }
}