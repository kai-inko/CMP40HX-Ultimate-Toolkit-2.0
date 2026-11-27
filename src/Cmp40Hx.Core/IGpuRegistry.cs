using System.Collections.Generic;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// The registry operations the GPU tab needs. Real code uses <see cref="WindowsGpuRegistry"/>;
    /// tests use an in-memory fake, so the logic can be checked without touching the machine.
    /// A null return from a Get method means "value does not exist".
    /// </summary>
    public interface IGpuRegistry
    {
        // ---- HKLM\SYSTEM\CurrentControlSet\Control\Class\{4d36e968-...} (display adapters) ----
        IList<string> GetDisplayClassSubkeys();
        object GetClassValue(string subkey, string name);
        void SetClassString(string subkey, string name, string value);
        void DeleteClassValue(string subkey, string name);

        // ---- HKLM\SYSTEM\CurrentControlSet\Enum\PCI ----
        IList<PciDriverBinding> GetPciDriverBindings();

        // ---- HKCU\Software\Microsoft\DirectX\<relativeKey> ----
        bool DxKeyExists(string relativeKey);
        void DxCreateKey(string relativeKey);
        object GetDxValue(string relativeKey, string name);
        void SetDxDword(string relativeKey, string name, int value);
        void SetDxString(string relativeKey, string name, string value);

        // ---- HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\OpenGLDrivers\MSOGL (view = 32 or 64) ----
        object GetMsoglValue(int view, string name);
        void EnsureMsoglKey(int view);
        void SetMsoglString(int view, string name, string value);
        void SetMsoglDword(int view, string name, int value);
    }
}
