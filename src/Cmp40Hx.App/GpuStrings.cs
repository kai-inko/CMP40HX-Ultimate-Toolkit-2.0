using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    /// <summary>Captions of the "GPU mặc định" tab.</summary>
    internal static class StringsGpu
    {
        public const string TabTitle = "GPU mặc định";
        public const string Title = "Chọn GPU mặc định";
        public const string Info = "Thiết lập GPU hiệu năng cao mặc định cho DirectX và ICD mặc định cho OpenGL, dựa theo select_default_GPU.";
        public const string ButtonScan = "Quét lại danh sách GPU";
        public const string ButtonClearLog = "Xoá log";
        public const string ButtonOpenSettings = "Mở Cài đặt đồ hoạ Windows";
        public const string ButtonSetDx = "Đặt làm GPU hiệu năng cao (DirectX)";
        public const string ButtonSetGl = "Đặt làm ICD OpenGL mặc định (cần khởi động lại)";
        public const string GroupLog = "Log thay đổi (trực tiếp)";

        public const string NotScanned = "● Chưa quét.";
        public const string NoGpuFound = "● Không tìm thấy GPU nào trong registry.";
        public const string NoGpuFoundLog = "  [!] Không tìm thấy GPU nào trong registry.";
        public const string FoundCount = "● Tìm thấy {0} GPU.";
        public const string ScanHeader = "-- Quét danh sách GPU --";
        public const string ScanFailed = "Không quét được registry: ";
        public const string TabReady = "Tab GPU mặc định đã sẵn sàng.";
        public const string OpenGlYes = "OpenGL: có";
        public const string OpenGlNo = "OpenGL: không";
        public const string AdapterLine = "{0}   [{1}]   {2}";
        public const string AdapterLogLine = "  [{0}] {1} | {2} | {3}";

        public const string SelectFirst = "Hãy chọn một GPU trong danh sách trước.";
        public const string NoOpenGlWarning = "GPU '{0}' không có sẵn OpenGL ICD, không thể đặt làm mặc định.";
        public const string ConfirmOpenGl = "Đặt '{0}' làm ICD OpenGL mặc định cho toàn hệ thống?\r\n\r\n"
            + "Thao tác này thay đổi registry OpenGL (32-bit và 64-bit) và có thể ảnh hưởng đến các GPU khác. "
            + "Cần khởi động lại máy để có hiệu lực.";
        public const string OpenGlMissing = "GPU này không có sẵn OpenGL ICD (thiếu OpenGLDriverName/Wow trong registry).";

        public const string DxHeader = "== Đặt GPU hiệu năng cao (DirectX): {0} ==";
        public const string DxDone = "== Hoàn tất DirectX ==";
        public const string DxStatusDone = "● Đã đặt '{0}' làm GPU hiệu năng cao cho DirectX.";
        public const string GlHeader = "== Đặt ICD OpenGL mặc định: {0} ==";
        public const string GlDll64 = "  DLL 64-bit: {0}";
        public const string GlDll32 = "  DLL 32-bit: {0}";
        public const string GlDone = "== Hoàn tất OpenGL. Cần khởi động lại máy để có hiệu lực. ==";
        public const string GlStatusDone = "● Đã đặt '{0}' làm ICD OpenGL mặc định. Hãy khởi động lại máy.";
        public const string ErrorLog = "  [!] LỖI: {0}";
        public const string ErrorStatus = "● Lỗi: {0}";
        public const string OpenSettingsLog = "Mở ms-settings:display-advancedgraphics";

        public const string ValueMissing = "(chưa có)";
        public const string ValueDeleted = "(đã xoá)";
        public const string KeyCreated = "  + Đã tạo khoá {0}";
        public const string ValueKept = "  = {0} : giữ nguyên [{1}]";
        public const string ValueChanged = "  ~ {0} : {1}  →  {2}";
        public const string AdapterSection = "  [{0}] {1}";
        public const string AdapterSkipped = "  - Bỏ qua {0} (không có OpenGL ICD)";
    }

    /// <summary>Turns the structured progress of <see cref="DefaultGpuService"/> into Vietnamese log lines.</summary>
    internal static class GpuLogText
    {
        public static string Format(GpuLogEntry entry)
        {
            switch (entry.Kind)
            {
                case GpuLogKind.KeyCreated:
                    return string.Format(StringsGpu.KeyCreated, entry.Subject);
                case GpuLogKind.AdapterSection:
                    return string.Format(StringsGpu.AdapterSection, entry.Adapter.ClassSubkey, entry.Adapter.Description);
                case GpuLogKind.AdapterSkipped:
                    return string.Format(StringsGpu.AdapterSkipped, entry.Adapter.Description);
                default:
                    RegistryChange c = entry.Change;
                    string old = string.IsNullOrEmpty(c.OldValue) ? StringsGpu.ValueMissing : c.OldValue;
                    string now = string.IsNullOrEmpty(c.NewValue) ? StringsGpu.ValueDeleted : c.NewValue;
                    return c.IsUnchanged
                        ? string.Format(StringsGpu.ValueKept, c.Label, now)
                        : string.Format(StringsGpu.ValueChanged, c.Label, old, now);
            }
        }
    }
}
