using System.Collections.Generic;
using System.Text.RegularExpressions;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    /// <summary>Vietnamese text of every <see cref="DrvMsg"/>. Core only sends codes and arguments.</summary>
    internal static class DrvMessages
    {
        private static readonly Regex Placeholder = new Regex(@"\{(\d+)\}");

        private static readonly Dictionary<DrvMsg, string> Texts = new Dictionary<DrvMsg, string>
        {
            { DrvMsg.TabReady, "Tab Tải driver đã sẵn sàng." },

            { DrvMsg.HeaderPrepareAll, "=== Tải toàn bộ mục còn thiếu (lấy bản mới nhất từ repository) ===" },
            { DrvMsg.HeaderUpdateLatest, "=== Tải về bản mới nhất (chỉ cập nhật mục đã có) ===" },
            { DrvMsg.HeaderOnlyUnlocker, "=== Tải chỉ Unlocker ===" },
            { DrvMsg.HeaderDartraidenPrepare, "== Dartraiden: chuẩn bị driver ==" },
            { DrvMsg.HeaderFixDriverPrepare, "== Driver 40HX: tải từ Google Drive ==" },
            { DrvMsg.HeaderDartraidenCheck, "== Dartraiden: kiểm tra bản patch mới nhất ==" },
            { DrvMsg.HeaderUnlockerCheck, "== Unlocker: kiểm tra bản exe mới nhất ==" },

            { DrvMsg.StatusDartraidenFound, "✔ Dartraiden: {0}  (DriverVer {1})" },
            { DrvMsg.StatusDartraidenMissing, "✖ Dartraiden: chưa có (hoặc chưa được patch)" },
            { DrvMsg.StatusFixFound, "✔ 40HX: {0}  (DriverVer {1})" },
            { DrvMsg.StatusFixMissing, "✖ 40HX: chưa có" },
            { DrvMsg.StatusUnlockerOk, "✔ Unlocker: đủ 3 tệp exe{0}" },
            { DrvMsg.StatusUnlockerMissing, "✖ Unlocker: thiếu {0}" },
            { DrvMsg.StatusAllItemsPresent, "Cả ba mục đã có sẵn" },
            { DrvMsg.StatusNoItemsToUpdate, "Chưa có mục nào được tải để cập nhật" },
            { DrvMsg.StatusDoneOk, "Hoàn tất tải các mục còn thiếu" },
            { DrvMsg.StatusDoneWithErrors, "Xong nhưng có {0} lỗi - xem log" },
            { DrvMsg.StatusUpdateCheckedComplete, "Đã kiểm tra và cập nhật xong" },
            { DrvMsg.StatusUnlockerDownloaded, "Đã tải xong Unlocker" },
            { DrvMsg.StatusReady, "Sẵn sàng" },

            { DrvMsg.DartraidenQueryingGitHub, "-> Đang truy vấn bản patch Dartraiden mới nhất từ GitHub repository..." },
            { DrvMsg.DartraidenCheckingLatestPatch, "Đang kiểm tra bản patch Dartraiden mới nhất..." },
            { DrvMsg.DartraidenAskingGitHubLatest, "Đang hỏi GitHub bản patch mới nhất..." },
            { DrvMsg.DartraidenLatestPatchTag, "  Bản patch mới nhất: {0}" },
            { DrvMsg.DartraidenReleaseFiles, "  Tệp có trong release: {0}" },
            { DrvMsg.DartraidenSelectedAsset, "  Chọn: {0}  (NVENC: {1})" },
            { DrvMsg.DartraidenNvencNotFoundFallback, "Không tìm thấy bản patch NVENC, chuyển sang tải bản thường" },
            { DrvMsg.DartraidenLocalAndRemoteVersion, "  Bản patch trên máy: {0} | mới nhất trên GitHub: {1}" },
            { DrvMsg.DartraidenNoLocalVersion, "  Chưa có driver đã patch trên máy | mới nhất trên GitHub: {0}" },
            { DrvMsg.DartraidenAlreadyLatest, "  ✔ Đã là bản mới nhất, không cần tải driver NVIDIA." },
            { DrvMsg.DartraidenNewPatchFound, "  Có bản patch mới ({0}): tải driver NVIDIA tương ứng và patch." },
            { DrvMsg.DartraidenAlreadyExists, "✔ Driver Dartraiden đã có sẵn." },
            { DrvMsg.DartraidenSkippedNotDownloaded, "  - Bỏ qua Dartraiden: chưa từng tải trước đây." },
            { DrvMsg.DartraidenNewPatchLocation, "  Bản mới nằm ở: {0}" },
            { DrvMsg.DartraidenManualAssignNote, "  [i] Chưa tự đổi cấu hình. Muốn dùng bản này: Chuyển driver > Thiết lập driver > chọn thư mục mới." },
            { DrvMsg.DartraidenError, "  [!] LỖI Dartraiden: {0}" },

            { DrvMsg.NvidiaPackageUrl, "  Gói NVIDIA: {0}" },
            { DrvMsg.NvidiaFolderExistsUsingExisting, "  = Thư mục driver gốc đã có, dùng lại (không tải lại): {0}" },
            { DrvMsg.NvidiaUnpacking, "Đang giải nén {0}..." },
            { DrvMsg.NvidiaUnpackingTo, "  Giải nén vào: {0}" },

            { DrvMsg.FixDownloading, "-> Đang tải driver 40HX mới nhất..." },
            { DrvMsg.FixAlreadyExists, "✔ Driver 40HX đã có sẵn." },
            { DrvMsg.FixDownloadedArchive, "  Đã có: {0}" },
            { DrvMsg.FixUnpacking, "Đang giải nén driver 40HX..." },
            { DrvMsg.FixCopyingToFolder, "Đang chép vào thư mục driver 40HX..." },
            { DrvMsg.FixCopyComplete, "  Xong: ghi đè {0}, thêm mới {1} -> {2}" },
            { DrvMsg.FixError, "  [!] LỖI 40HX: {0}" },

            { DrvMsg.UnlockerQueryingGitHub, "-> Đang truy vấn bản Unlocker mới nhất từ GitHub repository..." },
            { DrvMsg.UnlockerCheckingLatest, "Đang kiểm tra bản unlocker mới nhất..." },
            { DrvMsg.UnlockerAlreadyExists, "✔ Unlocker binaries đã có sẵn." },
            { DrvMsg.UnlockerSkippedNotDownloaded, "  - Bỏ qua Unlocker: chưa từng tải trước đây." },
            { DrvMsg.UnlockerVersionStatus, "  Bản đã ghi nhận: {0} | mới nhất: {1} | thiếu exe: {2}" },
            { DrvMsg.UnlockerAlreadyLatest, "  ✔ Unlocker đã là bản mới nhất." },
            { DrvMsg.UnlockerUnpacking, "Đang giải nén unlocker..." },
            { DrvMsg.UnlockerFileUpdated, "  ~ đã cập nhật: {0}" },
            { DrvMsg.UnlockerMissingFileInArchive, "  [!] Không thấy {0} trong gói." },
            { DrvMsg.UnlockerWriteError, "  [!] Không ghi được {0} (đang chạy?): {1}" },
            { DrvMsg.UnlockerBackupCreated, "  Bản cũ được sao lưu ở: {0}" },
            { DrvMsg.UnlockerUpdatedToTag, "  ✔ Unlocker đã cập nhật lên {0}." },
            { DrvMsg.UnlockerSha256, "  SHA256: {0}" },
            { DrvMsg.UnlockerError, "  [!] LỖI Unlocker: {0}" },
            { DrvMsg.UnlockerReleaseNoZipFallback, "  [!] Release {0} không có tệp CMP40HXWindowsUnlock.zip, dùng bản v2.0.2." },
            { DrvMsg.UnlockerGitHubQueryFailedFallback, "  [!] Không hỏi được GitHub ({0}), dùng bản v2.0.2." },

            { DrvMsg.DownloadingLabel, "Đang tải {0}: {1} / {2} MB" },
            { DrvMsg.DownloadingLabelIndeterminate, "Đang tải {0}: {1} MB" },
            { DrvMsg.FileAlreadyInDownloadsSkipping, "  = {0} đã có sẵn trong downloads, bỏ qua tải." },
            { DrvMsg.SevenZipDownloadingLite, "  Không thấy 7-Zip, tải 7zr.exe từ www.7-zip.org..." },

            { DrvMsg.UnpackingPatch, "Đang giải nén bản patch..." },
            { DrvMsg.OverwritingPatchFiles, "Đang ghi đè tệp patch vào thư mục driver..." },
            { DrvMsg.UnpackingNestedArchive, "  Giải nén tiếp tệp lồng bên trong: {0}" },
            { DrvMsg.PatchFileCount, "  Bản patch chứa {0} tệp:" },
            { DrvMsg.PatchFileListEntry, "    {0}" },
            { DrvMsg.PatchFileListMore, "    ... và {0} tệp nữa" },
            { DrvMsg.PathMatchingRoot, "  Khớp theo đường dẫn: gốc patch = {0} ({1} tệp trùng)" },
            { DrvMsg.FileNameMatchingFallback, "  Không khớp theo đường dẫn, chuyển sang khớp theo tên tệp..." },
            { DrvMsg.OverwriteSummary, "  Xong: ghi đè {0}, thêm mới {1}." },
            { DrvMsg.FileOverwritten, "  ~ ghi đè: {0}" },
            { DrvMsg.FileAdded, "  + thêm mới: {0}" },
            { DrvMsg.FileSkippedNotInDriver, "  - bỏ qua (driver không có tệp này): {0}" },
            { DrvMsg.DriverFolderAssignedToProfile, "  Đã gán vào Thiết lập driver ({0})." },
            { DrvMsg.DownloadedFileDeleted, "  Đã xoá tệp tải về: {0}" },
            { DrvMsg.DownloadedFileDeleteFailed, "  [!] Không xoá được {0} : {1}" },

            { DrvMsg.ErrorDiskSpace, "Ổ {0} chỉ còn {1} GB trống, cần khoảng {2} GB." },
            { DrvMsg.ErrorNvidiaDownloadNotFound, "Không tìm thấy gói driver NVIDIA Desktop {0} trên us.download.nvidia.com. {1}" },
            { DrvMsg.ErrorGoogleDriveDirectDownloadFailed, "Google Drive không cho tải trực tiếp (hết lượt tải hoặc file không công khai). Hãy tải thủ công, giải nén vào thư mục \"(FIX LOL) Driver 40HX\"." },
            { DrvMsg.ErrorGoogleDriveConfirmLoop, "Google Drive liên tục trả về trang xác nhận. Hãy tải thủ công." },
            { DrvMsg.Error7ZipExitCode, "7-Zip báo lỗi (mã {0}) khi giải nén {1}." },
            { DrvMsg.Error7ZipRequired, "Cần cài 7-Zip để giải nén định dạng '{0}'. Cài 7-Zip rồi chạy lại." },
            { DrvMsg.ErrorDartraidenNoReleaseFound, "Không tìm thấy bản patch Windows >= {0} trên GitHub." },
            { DrvMsg.ErrorDartraidenReleaseNoAssets, "Release {0} không có tệp nén patch." },
            { DrvMsg.ErrorSetupExeNotFound, "Giải nén xong nhưng không thấy setup.exe trong {0}." },
            { DrvMsg.ErrorEmptyPatchFolder, "Giải nén bản patch ra thư mục rỗng. Kiểm tra tệp trong downloads\\ và 7-Zip." },
            { DrvMsg.ErrorPatchNoFileNameMatch, "Không tệp nào trong bản patch trùng tên với tệp trong driver gốc. Có thể đã chọn nhầm tệp patch hoặc nhầm gói Notebook/Desktop; xem danh sách tệp ở log." },
            { DrvMsg.ErrorDartraidenInfValidationFailed, "Đã patch nhưng không nhận được đúng 1 INF Display chứa DEV_1F0B. Kiểm tra thư mục thủ công." },
            { DrvMsg.ErrorFixInfValidationFailed, "Không nhận được đúng 1 INF Display chứa DEV_1F0B trong thư mục driver 40HX. Kiểm tra thủ công." },
            { DrvMsg.ErrorUnlockerPartialUpdate, "Chỉ cập nhật được {0}/{1} tệp exe." },
            { DrvMsg.ErrorNewDriverFolderInvalid, "Đã tải nhưng thư mục driver mới không hợp lệ (xem log)." },
            { DrvMsg.Error, "{0}" }
        };

        public static string Format(DrvMsg msg, params string[] args)
        {
            string template;
            if (!Texts.TryGetValue(msg, out template)) template = msg.ToString();

            string[] values = args ?? new string[0];
            return Placeholder.Replace(template, m =>
            {
                int index = int.Parse(m.Groups[1].Value);
                return index < values.Length ? values[index] : string.Empty;
            });
        }

        /// <summary>True for the Error* members, which carry bare text without the "[!] LỖI" marker.</summary>
        public static bool IsBareError(DrvMsg msg)
        {
            return msg.ToString().StartsWith("Error");
        }
    }

    /// <summary>Captions of the "Tải driver" tab.</summary>
    internal static class StringsDownload
    {
        public const string TabTitle = "Tải driver";
        public const string Title = "Tải và chuẩn bị Driver và unlocker";
        public const string Info = "Kiểm tra driver và unlocker. Mục nào thiếu sẽ được tải và xử lý: Dartraiden = driver NVIDIA gốc + bản patch (ghi đè); 40HX = tải từ Google Drive rồi giải nén; Unlocker = tải 3 tệp exe từ GitHub.";
        public const string GroupStatus = "Trạng thái";
        public const string SectionDriver = "Driver";
        public const string SectionBenchmark = "Benchmark";
        public const string SectionMaintenance = "Bảo trì";
        public const string ShowAdvanced = "Tùy chọn nâng cao…";
        public const string HideAdvanced = "Ẩn tùy chọn nâng cao";
        public const string OpenDriverFolder = "Mở thư mục driver";
        public const string DriverFolderNotFound = "Chưa có thư mục tải driver. Hãy tải một gói driver trước.";
        public const string OpenDriverFolderError = "Không mở được thư mục driver.";
        public const string DartUnchecked = "Driver Dartraiden: chưa kiểm tra";
        public const string FixUnchecked = "Driver 40HX: chưa kiểm tra";
        public const string UnlockerUnchecked = "Unlocker: chưa kiểm tra";
        public const string DriveVersion = "Bản NVIDIA";
        public const string OpenDriveRelease = "Xem driver và patch trên Google Drive";
        public const string OpenDriveError = "Không mở được thư mục trên Google Drive.";
        public const string PreferNvenc = "Ưu tiên bản patch NVENC-NvFBC (nếu có)";
        public const string RainCandyMode = "Chế độ tải RainCandy 460.89";
        public const string ButtonRainCandy = "Chỉ tải RainCandy 460.89";
        public const string ButtonPrepare = "Tải toàn bộ mục còn thiếu";
        public const string ButtonUnlocker = "Chỉ tải Unlocker";
        public const string ButtonNvidiaOnly = "Tải NVIDIA gốc";
        public const string ButtonPatchOnly = "Tải patch Dartraiden";
        public const string ButtonApplyPatch = "Áp dụng patch đã giải nén";
        public const string PickExtractedPatch = "Chọn thư mục patch đã giải nén";
        public const string PickExtractedNvidia = "Chọn thư mục gốc của bộ cài NVIDIA đã giải nén";
        public const string ConfirmApplyPatch = "Nguồn patch:\n{0}\n\nBộ cài NVIDIA đích:\n{1}\n\nCác tệp trùng sẽ bị ghi đè. Hãy dùng bản sao nếu cần giữ bản gốc. Nếu hủy hoặc gặp lỗi, các tệp đã chép sẽ không được khôi phục.\n\nTiếp tục?";
        public const string ButtonFixOnly = "Tải gói 40HX";
        public const string ButtonBenchmarkFiles = "Khôi phục tệp benchmark";
        public const string ButtonBenchmarkInstall = "Cài bộ benchmark";
        public const string ButtonClpeak = "Cài clpeak";
        public const string BenchmarkInstallConfirm = "Cài vào thư mục Benchmarks. Python chạy với quyền quản trị; chỉ tiếp tục nếu bạn tin cậy thư mục bộ công cụ. Không chỉnh PATH, không cài driver hoặc CUDA Toolkit toàn hệ thống. Bộ CUDA 13.5 dành cho driver 621.01 / R620 trở lên.";
        public const string BenchmarkReuse = "Đã có {0} trong bộ công cụ.\r\nCó: giữ bản hiện tại. Không: cài hoặc cập nhật lại. Hủy: dừng.";
        public const string RemoveBenchmarkEnv = "Gỡ Python cục bộ";
        public const string RemoveBenchmarkScripts = "Xóa tệp .py";
        public const string BenchmarkInstalling = "Đang cài bộ benchmark. Quá trình có thể mất vài phút…";
        public const string BenchmarkInstalled = "Đã xử lý xong các thành phần đã chọn.";
        public const string ButtonPython = "Cài Python";
        public const string ButtonPyTorch = "Cài PyTorch";
        public const string ButtonCuda = "Cài CUDA / CuPy";
        public const string BenchmarkFilesReady = "Tệp benchmark có sẵn tại: ";
        public const string ButtonUpdate = "Tải bản mới nhất (chỉ cập nhật mục đã có)";
        public const string ButtonPreviousPackage = "Chọn lại gói driver trước";
        public const string ButtonDeleteFolder = "Xóa thư mục driver...";
        public const string PreviousPackageMissing = "Không tìm thấy gói Work đã tải có phiên bản cũ hơn.";
        public const string PreviousPackageChanged = "Gói driver hoặc hồ sơ Work đã thay đổi. Vui lòng thử lại.";
        public const string PreviousPackageConfirm = "Chọn gói Work {0}?\n{1}\n\nKhông thay đổi driver Windows.";
        public const string PreviousPackageDone = "Đã chọn gói Work: ";
        public const string DeleteFolderPrompt = "Chọn thư mục driver cũ, mới hoặc tùy chỉnh.";
        public const string DeleteFolderConfirm = "Đưa thư mục này vào Thùng rác?\n\n{0}\n\nNếu không thể đưa vào Thùng rác, Windows có thể hỏi có xóa vĩnh viễn không.";
        public const string DeleteFolderProtected = "Không thể xóa thư mục hệ thống, thư mục ứng dụng, đường dẫn liên kết hoặc thư mục đang dùng trong hồ sơ Work/Game.";
        public const string DeleteFolderDone = "Đã xóa khỏi vị trí cũ: ";
        public const string ButtonCancel = "Hủy";
        public const string GroupLog = "Log (trực tiếp)";
        public const string ErrorPrefix = "Lỗi: ";
        public const string Cancelled = "Đã hủy";
        public const string UnlockerTagSuffix = " ({0})";
    }
}
