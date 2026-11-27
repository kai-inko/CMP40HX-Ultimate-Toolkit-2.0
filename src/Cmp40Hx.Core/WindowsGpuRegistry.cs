using System;
using System.Collections.Generic;
using System.Security;
using Microsoft.Win32;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// The real registry behind <see cref="IGpuRegistry"/>. Class and Enum keys are read from the 64-bit view
    /// (the app only runs as a 64-bit process); MSOGL is read and written in the 32-bit or 64-bit view that the
    /// caller names, which replaces the reg.exe calls of the PowerShell version.
    /// </summary>
    public sealed class WindowsGpuRegistry : IGpuRegistry
    {
        private const string ClassPath = @"SYSTEM\CurrentControlSet\Control\Class\" + GpuScanner.DisplayClassGuid;
        private const string EnumPciPath = @"SYSTEM\CurrentControlSet\Enum\PCI";
        private const string DxRoot = @"Software\Microsoft\DirectX";
        private const string MsoglPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\OpenGLDrivers\MSOGL";

        // ---- display class ----

        public IList<string> GetDisplayClassSubkeys()
        {
            var result = new List<string>();
            using (RegistryKey key = OpenLocalMachine(RegistryView.Registry64, ClassPath, false))
            {
                if (key == null) return result;
                foreach (string name in key.GetSubKeyNames())
                {
                    if (IsFourDigits(name)) result.Add(name);
                }
            }
            return result;
        }

        public object GetClassValue(string subkey, string name)
        {
            using (RegistryKey key = OpenLocalMachine(RegistryView.Registry64, ClassPath + "\\" + subkey, false))
            {
                return key == null ? null : key.GetValue(name, null);
            }
        }

        public void SetClassString(string subkey, string name, string value)
        {
            using (RegistryKey key = OpenLocalMachine(RegistryView.Registry64, ClassPath + "\\" + subkey, true))
            {
                if (key == null) throw new InvalidOperationException("Registry key not found: " + ClassPath + "\\" + subkey);
                key.SetValue(name, value, RegistryValueKind.String);
            }
        }

        public void DeleteClassValue(string subkey, string name)
        {
            using (RegistryKey key = OpenLocalMachine(RegistryView.Registry64, ClassPath + "\\" + subkey, true))
            {
                if (key != null) key.DeleteValue(name, false);
            }
        }

        // ---- Enum\PCI ----

        public IList<PciDriverBinding> GetPciDriverBindings()
        {
            var result = new List<PciDriverBinding>();
            using (RegistryKey pci = OpenLocalMachine(RegistryView.Registry64, EnumPciPath, false))
            {
                if (pci == null) return result;
                foreach (string deviceName in pci.GetSubKeyNames())
                {
                    using (RegistryKey device = TryOpenSubKey(pci, deviceName))
                    {
                        if (device == null) continue;
                        foreach (string instanceName in device.GetSubKeyNames())
                        {
                            using (RegistryKey instance = TryOpenSubKey(device, instanceName))
                            {
                                if (instance == null) continue;
                                string driver = instance.GetValue("Driver", null) as string;
                                if (string.IsNullOrEmpty(driver)) continue;
                                result.Add(new PciDriverBinding { PciKeyName = deviceName, DriverValue = driver });
                            }
                        }
                    }
                }
            }
            return result;
        }

        // ---- HKCU\Software\Microsoft\DirectX ----

        public bool DxKeyExists(string relativeKey)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(DxRoot + "\\" + relativeKey, false))
            {
                return key != null;
            }
        }

        public void DxCreateKey(string relativeKey)
        {
            using (Registry.CurrentUser.CreateSubKey(DxRoot + "\\" + relativeKey)) { }
        }

        public object GetDxValue(string relativeKey, string name)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(DxRoot + "\\" + relativeKey, false))
            {
                return key == null ? null : key.GetValue(name, null);
            }
        }

        public void SetDxDword(string relativeKey, string name, int value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(DxRoot + "\\" + relativeKey))
            {
                key.SetValue(name, value, RegistryValueKind.DWord);
            }
        }

        public void SetDxString(string relativeKey, string name, string value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(DxRoot + "\\" + relativeKey))
            {
                key.SetValue(name, value, RegistryValueKind.String);
            }
        }

        // ---- HKLM\...\OpenGLDrivers\MSOGL ----

        public object GetMsoglValue(int view, string name)
        {
            using (RegistryKey key = OpenLocalMachine(ToView(view), MsoglPath, false))
            {
                return key == null ? null : key.GetValue(name, null);
            }
        }

        public void EnsureMsoglKey(int view)
        {
            using (CreateMsoglKey(view)) { }
        }

        public void SetMsoglString(int view, string name, string value)
        {
            using (RegistryKey key = CreateMsoglKey(view))
            {
                key.SetValue(name, value, RegistryValueKind.String);
            }
        }

        public void SetMsoglDword(int view, string name, int value)
        {
            using (RegistryKey key = CreateMsoglKey(view))
            {
                key.SetValue(name, value, RegistryValueKind.DWord);
            }
        }

        // ---- helpers ----

        private static RegistryView ToView(int view)
        {
            if (view == 32) return RegistryView.Registry32;
            if (view == 64) return RegistryView.Registry64;
            throw new ArgumentOutOfRangeException("view", "Registry view must be 32 or 64.");
        }

        private static RegistryKey OpenLocalMachine(RegistryView view, string path, bool writable)
        {
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
            {
                return baseKey.OpenSubKey(path, writable);
            }
        }

        private static RegistryKey CreateMsoglKey(int view)
        {
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, ToView(view)))
            {
                return baseKey.CreateSubKey(MsoglPath);
            }
        }

        /// <summary>Some Enum keys deny access even to administrators; those devices are not display adapters we can use.</summary>
        private static RegistryKey TryOpenSubKey(RegistryKey parent, string name)
        {
            try { return parent.OpenSubKey(name, false); }
            catch (SecurityException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static bool IsFourDigits(string text)
        {
            if (text == null || text.Length != 4) return false;
            foreach (char c in text)
            {
                if (c < '0' || c > '9') return false;
            }
            return true;
        }
    }
}
