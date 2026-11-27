using System.Collections.Generic;
using System.Text;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    /// <summary>Vietnamese text of the tab "Quản lý Unlocker". Core never contains any of it.</summary>
    internal static class StringsUnlocker
    {
        public const string TabTitle = "Quản lý Unlocker";
        public const string ComponentsGroup = "1. Thành phần và môi trường";
        public const string PolicyGroup = "2. Policy Gen2";
        public const string LogGroup = "3. Log hoạt động (trực tiếp)";
        public const string Intro = "Mọi thao tác đều hỏi xác nhận; log hiện ở mục 3.";

        public const string InstallSelectedButton = "Cài đặt các mục đã chọn";
        public const string InstallFullButton = "Cài đặt toàn bộ";
        public const string InspectButton = "Kiểm tra tệp 40HXInstaller.exe";
        public const string CheckButton = "Chạy 40HXCheck.exe";
        public const string SavedReportButton = "Báo cáo đã lưu…";
        public const string StopButton = "Dừng";
        public const string UninstallButton = "Chạy 40HXUninstaller.exe";
        public const string SavePolicyButton = "Lưu policy";
        public const string RunNowButton = "Chạy Gen2 ngay bây giờ (chỉ lần này)";
        public const string RunInstallButton = "Chạy Gen2 và cài tự khởi động";

        public const string PolicyIntro = "Driver policy: cách xử lý hai driver Gen2 sau khi mở khóa";
        public const string StrategyUnload = "Gỡ sau khi sử dụng (mặc định)";
        public const string StrategyRetry = "Thử lại khi lỗi";
        public const string StrategyWatchdog = "Giám sát liên tục";
        public const string Stage2 = "Tự động sử dụng phương án Stage2 khi không đạt Gen2 (Link Disable + PnP recovery)";
        public const string RetryCountLabel = "Số lần thử lại:";
        public const string IntervalLabel = "/ khoảng cách:";
        public const string MinutesLabel = "phút";

        /// <summary>The nine checkboxes, in the order of the tab (two columns of five and four).</summary>
        public static readonly string[] Options =
        {
            "Bật GSP (EnableGpuFirmware=1)",
            "Mở khóa Rebar (8 GB BAR1)",
            "Tự khởi động Gen2 khi đăng nhập",
            "Power: tắt PCIe link power saving",
            "Tắt bảo vệ thời gian thực của WinDefender",
            "Tạo EFI + mục khởi động firmware",
            "Triển khai driver Gen2 + loại trừ Defender",
            "Power: tắt Fast Startup",
            "Power: bật High-performance plan"
        };

        public const string NothingSelected = "Chưa chọn mục nào.";
        public const string OnlyFullInstallItems = "Driver Gen2 và EFI chỉ được triển khai bằng \"Cài đặt toàn bộ\"; không có mục nào khác để chạy.";
        public const string DriversEfiNote = "[i] Driver Gen2 và EFI không nằm trong lần này; dùng \"Cài đặt toàn bộ\" để triển khai chúng.";
        public const string Stopped = "Đã dừng theo yêu cầu. Một số thay đổi có thể đã được áp dụng.";
        public const string ErrorPrefix = "[!] LỖI: ";
        public const string CheckHint = "[i] Bấm \"Chạy 40HXCheck.exe\" để xác nhận trạng thái (sau khi khởi động lại máy nếu cần).";
        public const string RebootHint = "[i] Nên khởi động lại máy để các thay đổi có hiệu lực.";
        public const string Gen2NowTitle = "== Chạy Gen2 ngay (chỉ phiên này) ==";
        public const string Gen2InstallTitle = "== Chạy Gen2 và cài tự khởi động ==";
        public const string Gen2Step1 = "[Gen2] Bước 1/2: mở khoá phiên này...";
        public const string Gen2Step2 = "[Gen2] Bước 2/2: đăng ký tự khởi động khi đăng nhập...";
        public const string Gen2NoBackup1 = "[!] Chưa có bản sao lưu driver Gen2 nên tác vụ đăng nhập sẽ không có gì để nạp.";
        public const string Gen2NoBackup2 = "[!] Hãy chạy \"Cài đặt toàn bộ\" trước (sẽ triển khai driver), rồi bấm nút này lại.";
        public const string FullInstallTitle = "== Cài đặt toàn bộ ==";
        public const string FullInstallNote = "[i] Cài đặt nguồn / Defender của các ô đã chọn không nằm trong bước này; dùng \"Cài đặt các mục đã chọn\" nếu cần.";
        public const string SelectedTitle = "== Cài đặt các mục đã chọn ==";
        public const string UninstallTitle = "== Gỡ cài đặt ==";
        public const string UninstallDone = "== Gỡ cài đặt xong. Nên khởi động lại máy. ==";
        public const string UninstallPowerNote = "[i] Cài đặt nguồn điện không được khôi phục.";
        public const string CheckTitle = "== Chạy 40HXCheck ==";
        public const string CheckRunning = "Đang kiểm tra phần cứng (chạy ẩn)...";
        public const string CheckStale = "[!] Không thấy báo cáo mới: diagnose.txt thiếu, trống hoặc cũ hơn lần chạy này.";
        public const string DefenderRestored = "[i] Đã bật lại bảo vệ thời gian thực của Defender.";
        public const string DefenderCheckFailed = "[i] Không thể kiểm tra/khôi phục Defender: ";
        public const string Inspecting = "Đang kiểm tra: ";
        public const string InspectNotFound = "Không tìm thấy tệp.";
        public const string InspectMatch = "Khớp bản 1.9.7 đã kiểm tra.";
        public const string InspectMismatch = "Không khớp bản 1.9.7 đã kiểm tra.";
        public const string InspectUnreadable = "Không thể đọc tệp: ";
        public const string PolicyDraftSaved = "Đã lưu bản nháp policy trong thư mục Toolkit.";
        public const string PolicyLiveSaved = "Đã ghi policy vào HKLM\\SOFTWARE\\40HXUnlock.";
        public const string PolicyDraftOnly = "[i] Unlocker chưa được cài nên chỉ lưu bản nháp; policy sẽ được ghi vào registry khi chạy \"Chạy Gen2 và cài tự khởi động\".";
        public const string PolicySaveFailed = "Không thể lưu policy: ";
        public const string PolicyLoadFailed = "Không thể đọc policy: ";
        public const string AskDefenderRestore = "Bảo vệ thời gian thực của Defender đang TẮT. Bật lại không?";
        public const string StateInstalled = "Unlocker: đã cài đặt (theo registry, driver sao lưu hoặc tác vụ Gen2).";
        public const string StateNotInstalled = "Unlocker: chưa cài đặt.";
        public const string StateUnknown = "Không đọc được trạng thái cài đặt: ";

        public const string ConfirmGen2Now =
            "Chạy 40HXInstaller.exe -gen2 (chỉ phiên này)?\r\n\r\n"
            + "Thao tác thử đưa liên kết PCIe lên Gen2 bằng driver Gen2: thay đổi driver và phần cứng thật trên máy này.\r\n"
            + "Hành vi của tệp chưa được xác minh. Nên lưu công việc trước.";

        public const string ConfirmGen2Install =
            "Lưu policy, chạy 40HXInstaller.exe -gen2, rồi đăng ký tự khởi động (-task -y)?\r\n\r\n"
            + "Thao tác thay đổi driver, phần cứng và tác vụ khi đăng nhập thật trên máy này.\r\n"
            + "Hành vi của tệp chưa được xác minh. Nên lưu công việc trước.";

        public const string ConfirmFullInstall =
            "Cài đặt toàn bộ chạy 40HXInstaller.exe -y.\r\n\r\n"
            + "Theo bản PowerShell gốc, thao tác này triển khai:\r\n"
            + " - tác vụ đã lên lịch và tự khởi động Gen2\r\n"
            + " - mục khởi động firmware và EFI trên ESP\r\n"
            + " - driver Gen2 và loại trừ Defender\r\n"
            + " - thiết lập GSP (EnableGpuFirmware)\r\n\r\n"
            + "Hành vi của tệp chưa được xác minh trên bản này. Nên tạo điểm khôi phục hệ thống trước. Tiếp tục?";

        public const string ConfirmUninstall =
            "Thao tác này sẽ gỡ bỏ hoàn toàn bản mở khoá:\r\n"
            + " - tác vụ đã lên lịch và tự khởi động Gen2\r\n"
            + " - mục khởi động firmware và EFI trên ESP\r\n"
            + " - driver Gen2 và loại trừ Defender\r\n"
            + " - thiết lập GSP (EnableGpuFirmware)\r\n\r\n"
            + "Cài đặt nguồn điện sẽ không được khôi phục. Tiếp tục?";

        public const string ConfirmCheck =
            "Chạy 40HXCheck.exe (chạy ẩn) và ghi báo cáo diagnose.txt?\r\n\r\n"
            + "Hành vi của tệp chưa được xác minh trên bản này.";

        private static KeyValuePair<string, string> P(string english, string vietnamese)
        {
            return new KeyValuePair<string, string>(english, vietnamese);
        }

        /// <summary>The 1.9.7 log dictionary, in its original order (earlier phrases are replaced first).</summary>
        public static readonly KeyValuePair<string, string>[] LogPhrases =
        {
            P("CMP 40HX Windows Unlock Installer", "Bộ cài đặt Mở khóa CMP 40HX Windows"),
            P("Tensor unlock (EFI V70 + GSP enable)", "Mở khóa Tensor (EFI V70 + Bật GSP)"),
            P("Detected an existing 40HX unlock install", "Phát hiện bản mở khóa 40HX đã được cài đặt từ trước"),
            P("User confirmed; continuing with the overwrite install.", "Người dùng đã xác nhận; tiếp tục cài đặt ghi đè."),
            P("Detecting GPU ... CMP 40HX found", "Phát hiện GPU ... Đã tìm thấy CMP 40HX"),
            P("Secure Boot check ... off/unavailable (OK)", "Kiểm tra Secure Boot ... đã TẮT / không khả dụng (OK)"),
            P("Test signing ... off (OK)", "Test signing ... đã TẮT (OK)"),
            P("needs no test signing at all", "không cần bật test signing"),
            P("Power settings (Fast Startup + PCIe link power saving)", "Thiết lập nguồn điện (Khởi động nhanh + Tiết kiệm điện PCIe)"),
            P("Fast Startup: already off (OK)", "Khởi động nhanh: đã tắt sẵn (OK)"),
            P("PCIe ASPM: already off (OK)", "PCIe ASPM: đã tắt sẵn (OK)"),
            P("Preparing Gen2 BYOVD drivers", "Đang chuẩn bị driver Gen2 BYOVD"),
            P("Copied ThrottleStop.sys", "Đã sao chép ThrottleStop.sys"),
            P("Copied WinRing0x64.sys", "Đã sao chép WinRing0x64.sys"),
            P("Service ThrottleStop registered", "Đã đăng ký dịch vụ ThrottleStop"),
            P("Service WinRing0_1_2_0 registered", "Đã đăng ký dịch vụ WinRing0"),
            P("loaded by the SYSTEM task after logon", "nhiệm vụ SYSTEM sẽ nạp sau khi đăng nhập"),
            P("Gen2 driver files are ready", "Tệp driver Gen2 đã sẵn sàng"),
            P("Defender exclusions (prevent accidental deletion)", "Danh sách loại trừ Defender (tránh bị xóa nhầm)"),
            P("Added ThrottleStop/WinRing0 driver files", "Đã thêm driver ThrottleStop/WinRing0 vào danh sách loại trừ Defender"),
            P("Deploying the unlock EFI and firmware boot entry", "Đang triển khai EFI mở khóa và mục khởi động firmware"),
            P("Deploying the unlock EFI to the system EFI partition", "Đang chép EFI mở khóa vào phân vùng EFI hệ thống"),
            P("Setting the firmware boot entry", "Đang thiết lập mục khởi động firmware"),
            P("Boot entry already exists; skipping", "Mục khởi động đã tồn tại; bỏ qua"),
            P("Boot entry set on top and verified", "Đã đưa mục khởi động 40HX Unlock lên ưu tiên 1"),
            P("enabled — 'norebar' cleared from the boot entry", "đã bật — đã xóa 'norebar' khỏi mục khởi động"),
            P("the unlock EFI resizes BAR1 to 8 GB at boot", "EFI mở khóa sẽ đổi kích thước BAR1 thành 8 GB khi khởi động"),
            P("Registering Gen2 logon autostart", "Đang đăng ký tự khởi động Gen2 khi đăng nhập"),
            P("Next reboot: the firmware will automatically run 40HX Unlock", "Lần khởi động tới: firmware sẽ tự chạy 40HX Unlock"),
            P("boot into Windows", "khởi động vào Windows"),
            P("no more black screen / dropped driver after unlock", "không còn bị màn hình đen / ngắt driver sau mở khóa"),
            P("After logon: Gen2 unlocks automatically", "Sau khi đăng nhập: PCIe Gen2 sẽ tự động mở khóa"),
            P("PCIe is not retrained during install", "PCIe chưa huấn luyện lại trong lúc cài (sẽ chạy khi đăng nhập)"),
            P("Verify after reboot: double-click 40HXCheck.exe", "Xác minh sau khi khởi động lại: chạy 40HXCheck.exe"),
            P("If test signing was just enabled", "Nếu vừa bật test signing"),
            P("Installation complete!", "Cài đặt hoàn tất!"),
            P("Checking GPU hardware state", "Đang kiểm tra trạng thái phần cứng GPU"),
            P("Unlock succeeded: Tensor at full power", "Mở khóa THÀNH CÔNG: Tensor Core hoạt động tối đa công suất"),
            P("SS0 register value", "Giá trị thanh ghi SS0"),
            P("Tensor status", "Trạng thái Tensor Core"),
            P("GSP firmware status", "Trạng thái Firmware GSP"),
            P("PCIe link speed", "Tốc độ liên kết PCIe"),
            P("BAR1 size (ReBAR)", "Kích thước BAR1 (ReBAR)"),
            P("Driver status", "Trạng thái nạp Driver"),
            P("Checking ReBAR configuration", "Đang kiểm tra cấu hình ReBAR"),
            P("Checking GSP enablement", "Đang kiểm tra việc bật GSP")
        };

        public static string Missing(string path)
        {
            return "[!] Không tìm thấy " + path + " — dùng tab Tải driver để tải Unlocker.";
        }

        public static string ExitCode(int code)
        {
            return "Mã thoát: " + code + (code == 0 ? " (thành công)" : " (lỗi)");
        }

        public static string ConfirmSelected(IEnumerable<string> names, bool needsFullInstall)
        {
            var sb = new StringBuilder("Chạy các mục đã chọn?\r\n\r\n");
            foreach (string name in names) sb.Append(" - ").Append(name).Append("\r\n");
            sb.Append("\r\nTrình cài đặt (nếu có) chạy ẩn; đây là thay đổi hệ thống thật trên máy này.");
            if (needsFullInstall) sb.Append("\r\n\r\nDriver Gen2 và EFI không nằm trong lần này.");
            return sb.ToString();
        }

        public static string HashMismatch(string hash)
        {
            return "40HXInstaller.exe có SHA-256 khác bản đã kiểm tra:\r\n" + hash + "\r\n\r\n"
                + "Hành vi của bản này chưa được kiểm tra. Vẫn chạy?";
        }

        public static string StepName(UnlockStep step)
        {
            switch (step)
            {
                case UnlockStep.EnableGsp: return Options[0];
                case UnlockStep.UnlockRebar: return Options[1];
                case UnlockStep.RegisterGen2Autostart: return Options[2];
                case UnlockStep.DisablePcieLinkPowerSaving: return Options[3];
                case UnlockStep.DisableDefenderRealtime: return Options[4];
                case UnlockStep.DisableFastStartup: return Options[7];
                case UnlockStep.EnableHighPerformancePlan: return Options[8];
                default: return step.ToString();
            }
        }

        public static string InstallSummary(IList<string> lines, bool anyFailed)
        {
            var sb = new StringBuilder("=== Tóm tắt cài đặt ===\r\n");
            foreach (string line in lines) sb.Append(line).Append("\r\n");
            sb.Append(anyFailed
                ? "Có mục lỗi: xem log phía trên."
                : "Tất cả mục đã chạy xong.");
            return sb.ToString();
        }

        private static string Mark(bool ok)
        {
            return ok ? "✔" : "✖";
        }

        /// <summary>The Vietnamese check summary, from the facts of diagnose.txt (the four cases of Show-VietnameseCheckSummary).</summary>
        public static string CheckSummary(DiagnoseReport r)
        {
            var sb = new StringBuilder();
            sb.Append("=== Kết quả 40HXCheck");
            if (r.Stamp.Length > 0) sb.Append(" (").Append(r.Stamp).Append(")");
            sb.Append(" ===\r\n");

            switch (r.Outcome)
            {
                case CheckOutcome.Success:
                    sb.Append("✔ Thành công: Tensor đã mở khóa và PCIe đạt Gen2.\r\n");
                    break;
                case CheckOutcome.Gen2NotReached:
                    sb.Append("⚠ Tensor đã mở khóa nhưng PCIe chưa đạt Gen2.\r\n");
                    if (r.Gen2ReachedBefore) sb.Append("  Gen2 từng đạt trước đó nhưng chưa giữ được ở lần khởi động này.\r\n");
                    break;
                case CheckOutcome.CannotMeasure:
                    sb.Append("✖ Không đo được: driver Gen2 chưa sẵn sàng.\r\n");
                    if (r.DriverFileMissing) sb.Append("  Thiếu tệp driver Gen2 trong System32.\r\n");
                    if (r.DriverStartFailed) sb.Append("  Driver Gen2 không khởi động được.\r\n");
                    if (r.DriverServiceDisabled) sb.Append("  Dịch vụ driver Gen2 đang bị tắt.\r\n");
                    break;
                default:
                    sb.Append("✖ Tensor vẫn đang bị khóa.\r\n");
                    break;
            }

            if (!r.HasBody) sb.Append("  Báo cáo trống.\r\n");
            if (r.StatusLine.Length > 0) sb.Append("Trạng thái báo cáo: ").Append(r.StatusLine).Append("\r\n");
            if (r.Ss0.Length > 0 || r.Ss1.Length > 0) sb.Append("SS0=").Append(r.Ss0).Append("  SS1=").Append(r.Ss1).Append("\r\n");
            sb.Append("PCIe: ").Append(r.PcieMeasured
                ? "Gen" + r.PcieGen + " (" + r.PcieSpeed + " GT/s) x" + r.PcieLanes
                : "không đo được").Append("\r\n");
            if (r.Bar1.Length > 0) sb.Append("BAR1: ").Append(r.Bar1).Append("\r\n");

            sb.Append("Thành phần: Tensor ").Append(Mark(r.TensorOk))
                .Append(" | Gen2 ").Append(Mark(r.Gen2Ok))
                .Append(" | ReBAR ").Append(Mark(r.RebarOk))
                .Append(" | GSP ").Append(Mark(r.GspOk))
                .Append(" | EFI ").Append(Mark(r.EfiOk)).Append("\r\n");
            sb.Append("Tác vụ Gen2: ").Append(r.TaskRegistered
                ? (r.TaskRunning ? "đã đăng ký, đang chạy" : "đã đăng ký")
                : "chưa đăng ký").Append("\r\n");

            if (r.FastStartupOn) sb.Append("[i] Fast Startup đang bật; nên tắt (ô \"Power: tắt Fast Startup\").\r\n");
            if (r.AspmOn) sb.Append("[i] PCIe ASPM đang bật; có thể cản trở Gen2 (ô \"Power: tắt PCIe link power saving\").\r\n");
            return sb.ToString().TrimEnd();
        }
    }
}
