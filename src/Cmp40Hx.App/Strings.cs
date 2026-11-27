namespace Cmp40Hx.App
{
    /// <summary>
    /// Vietnamese UI text. Every user-visible string lives here so an English set can be added later
    /// (this class becomes a .resx pair) without touching the forms.
    /// </summary>
    internal static class Strings
    {
        public const string AppTitle = "CMP40HX Ultimate Toolkit";
        public const string Need64Bit = "Chương trình chỉ chạy trên Windows 64-bit.";

        public const string HeaderTitle = "CMP40HX Ultimate Toolkit";
        public const string HeaderSubtitle = "Chuyển hồ sơ driver có kiểm tra - Unlock driver đến hiệu năng tối đa • Bản CMP 40HX";
        public const string TabDiagnostics = "Chẩn đoán và Chạy thử";

        public const string AdminYes = "Quyền quản trị: có";
        public const string AdminNo = "Quyền quản trị: KHÔNG (cần chạy với quyền Administrator)";

        public const string SelfTestButton = "Kiểm tra thư viện Native";
        public const string AuditButton = "Kiểm tra tổng hợp";
        public const string PcieButton = "Kiểm tra PCIe / VBIOS";
        public const string NvidiaButton = "Chi tiết NVIDIA / BAR1";
        public const string LiveLogTitle = "Nhật ký trực tiếp";
        public const string LiveLogClear = "Xóa nhật ký";
        public const string OpenDiagnosticsLog = "Xem kết quả trong Nhật ký trực tiếp";
        public const string DiagnosticsOutputReady = "Tác vụ đã kết thúc. Kết quả nằm trong Nhật ký trực tiếp.";
        public const string AuditRunning = "Đang thu thập dữ liệu chẩn đoán...";
        public const string AuditWindows = "Thiết bị và driver Windows";
        public const string AuditNvidia = "NVIDIA: PCIe, VBIOS và BAR1 (trực tiếp)";
        public const string AuditSaved = "Báo cáo Unlocker (lịch sử)";
        public const string NvidiaMissing = "Không tìm thấy nvidia-smi.exe trong thư mục hệ thống hoặc thư mục NVIDIA.";
        public const string NvidiaScope = "Liệt kê tất cả GPU NVIDIA mà driver nhận diện. Tốc độ PCIe hiện tại có thể giảm khi GPU rảnh; không dùng kết quả này để kết luận BIOS hay bản vá bị lỗi.";
        public const string ToolTimeout = "Hết thời gian chờ công cụ sau {0} giây.";
        public const string ToolExitCode = "Công cụ kết thúc với mã lỗi {0}.";
        public const string ToolNoOutput = "Công cụ không trả về dữ liệu.";
        public const string ToolOutputError = "Không đọc hết đầu ra của công cụ.";
        public const string SavedReportButton = "Đọc báo cáo Unlocker đã lưu";
        public const string ReadingSavedReport = "Đang đọc báo cáo Unlocker đã lưu...";
        public const string DiagnosticsBusy = "Đang chạy một tác vụ. Hãy thử mở báo cáo lại khi tác vụ hoàn tất.";
        public const string SavedReportNote = "Báo cáo đã lưu; có thể không phản ánh trạng thái hiện tại.";
        public const string SavedReportMissing = "Không tìm thấy báo cáo Unlocker đã lưu.";
        public const string SavedReportEmpty = "Báo cáo Unlocker đã lưu không có nội dung.";
        public const string BenchmarkButton = "Đo FP32 / FP16 / INT8 / INT4";
        public const string BenchmarkPython = "Chọn python.exe tin cậy đã cài PyTorch hỗ trợ CUDA";
        public const string BenchmarkMissing = "Không tìm thấy tệp chạy thử đi kèm: ";
        public const string BenchmarkScriptOld = "[--] Tệp benchmark cũ. Hãy dùng thư mục bản dựng mới hoặc sao lưu các tệp .py cũ rồi chọn Khôi phục tệp benchmark trong Tải driver.";
        public const string BenchmarkConfirm = "Python này sẽ chạy với quyền quản trị và tạo tải cho GPU. Chỉ tiếp tục nếu bạn tin cậy Python, các gói đã cài (PyTorch/CuPy) và thư mục Benchmarks của bộ công cụ.\r\n\r\n";
        public const string BenchmarkRunning = "Đang đo hiệu năng GPU…";
        public const string BenchmarkError = "Không hoàn tất phép đo: ";
        public const string BenchmarkCheckButton = "Kiểm tra công cụ benchmark đã cài";
        public const string BenchmarkCheckPython = "Chọn python.exe tin cậy cần kiểm tra";
        public const string BenchmarkCheckConfirm = "Python sẽ chạy với quyền quản trị và chạy phép thử INT8 / INT4 nhỏ trên GPU. Chỉ tiếp tục nếu bạn tin cậy Python, các thư viện và thư mục bộ công cụ.\r\n\r\n";
        public const string BenchmarkCheckRunning = "Đang kiểm tra môi trường benchmark…";
        public const string BenchmarkChecklistTitle = "Danh sách kiểm tra benchmark";
        public const string BenchmarkCheckScope = "[OK] đạt, [--] thiếu hoặc chưa đạt. Kiểm tra INT8 / INT4 có biên dịch CUDA nhưng không đo tốc độ.";
        public const string BenchmarkCheckNotRun = "Chưa kiểm tra. Bấm Kiểm tra công cụ benchmark bên dưới.";
        public const string BenchmarkGuideTitle = "Hướng dẫn cài đặt";
        public const string ClpeakButton = "Chạy clpeak";
        public const string ClpeakMissing = "Chưa có clpeak. Chọn Tải driver → Cài clpeak trước.";
        public const string ClpeakConfirm = "clpeak sẽ chạy với quyền quản trị và tạo tải GPU. Chỉ tiếp tục nếu bạn tin cậy clpeak và thư mục bộ công cụ.";
        public const string ClpeakRunning = "Đang đo tính toán và băng thông GPU bằng clpeak…";
        public const string ClpeakNoDevice = "clpeak không tìm thấy CMP 40HX trên CUDA. Không chạy phép đo.";
        public const string BenchmarkGuide = "1. Chọn Tải driver → Cài bộ benchmark để cài Python, PyTorch, CUDA / CuPy và clpeak vào Benchmarks.\r\n"
            + "2. Driver 621.01 / R620 trở lên: CUDA Python và CUDA 13.5 (NVRTC, header) được cài trong môi trường riêng; PyTorch dùng wheel CUDA 13.0. Không cần cài Toolkit toàn hệ thống.\r\n"
            + "3. Bấm Kiểm tra công cụ benchmark. Hộp chọn sẽ điền sẵn Python benchmark nếu có.\r\n"
            + "4. Bấm Chạy clpeak để đo tính toán và băng thông. Để chạy không cần quyền quản trị, mở PowerShell thường từ thư mục bộ công cụ:\r\n"
            + ".\\Benchmarks\\Run-FullBenchmark.ps1\r\n"
            + "Mặc định clpeak đo tính toán, băng thông bộ nhớ global/shared/texture và truyền PCIe. Thêm -BandwidthOnly để chỉ đo băng thông.\r\n"
            + "Phép đo clpeak tách riêng với benchmark Python. Cần thư viện cuBLASLt để hiện các dòng GEMM tương ứng.";
        public const string BenchmarkCheckPresent = "Có tệp";
        public const string BenchmarkCheckMissing = "Thiếu tệp";
        public const string ButtonsNote = "Chẩn đoán không thay đổi driver. Chạy thử tạo tải GPU và không cài thêm phần mềm.";
        public const string ShowAdvancedActions = "Tùy chọn nâng cao…";
        public const string HideAdvancedActions = "Ẩn tùy chọn nâng cao";
        public const string SelfTestPass = "ĐẠT: kích thước cấu trúc SetupAPI khớp bản 64-bit.";
        public const string SelfTestFail = "LỖI: có cấu trúc sai kích thước. KHÔNG dùng chức năng cài driver.";
        public const string SelfTestOs = "Hệ điều hành : ";
        public const string SelfTestProcess = "Tiến trình   : ";
        public const string SelfTestRuntime = ".NET runtime : ";
        public const string SelfTestFormat = "{0,-22} thực tế={1,5}  mong đợi={2,5}  {3}";
        public const string SelfTestMismatch = "SAI";

        public const string ReadError = "Không đọc được trạng thái: ";

        public const string FolderLabel = "Thư mục ứng dụng";
        public const string ConfigLabel = "Tệp cấu hình";
        public const string DeviceHeader = "Thiết bị CMP 40HX";
        public const string ProfilesHeader = "Hồ sơ đã lưu";
        public const string ResultHeader = "Kết luận";

        public const string DeviceNotFound = "Không tìm thấy CMP 40HX (hardware ID PCI\\VEN_10DE&DEV_1F0B).";
        public const string DeviceStatusOk = "hoạt động bình thường";
        public const string DeviceStatusProblem = "có lỗi, mã Device Manager = ";
        public const string NoDriver = "chưa cài driver (cài mới)";
        public const string NotSet = "(chưa thiết lập)";

        public const string SituationNotFound = "Không tìm thấy thiết bị CMP 40HX trong máy.";
        public const string SituationNoDriver = "Cài mới: card chưa có driver. Hãy tải và thiết lập driver ở các bước sau.";
        public const string SituationWork = "Đang ở chế độ LÀM VIỆC (GPU công suất tối đa).";
        public const string SituationGame = "Đang ở chế độ CHƠI GAME (LOL / Valorant).";
        public const string SituationUnknown = "Đã có driver nhưng chưa khớp hồ sơ nào đã lưu. Thông tin driver hiện tại hiển thị ở trên.";

        public const string LabelDescription = "Mô tả";
        public const string LabelInstanceId = "Instance ID";
        public const string LabelState = "Tình trạng";
        public const string LabelDriver = "Driver";
        public const string LabelVersion = "Phiên bản";
        public const string LabelDate = "Ngày driver";
        public const string LabelPublished = "INF đã cài";
        public const string LabelProvider = "Nhà cung cấp";
        public const string LabelSigner = "Chữ ký";
        public const string LabelWork = "Hồ sơ Làm việc";
        public const string LabelGame = "Hồ sơ Chơi game";
        public const string LabelModel = "Model giả lập";
        public const string ConfigExisting = "đã có";
    }
}
