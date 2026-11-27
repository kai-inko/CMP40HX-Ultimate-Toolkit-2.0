using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Sets the default GPU for DirectX and the default OpenGL ICD.
    /// Port of Set-DefaultDxGpu and Set-DefaultGlGpu (based on nethe's select_default_GPU).
    /// Progress is reported as structured entries; the UI formats them.
    /// </summary>
    public sealed class DefaultGpuService
    {
        public const string DxGraphicsSettingsKey = "GraphicsSettings";
        public const string DxUserGpuPreferencesKey = "UserGpuPreferences";
        public const string DxRootPath = @"HKCU\Software\Microsoft\DirectX";
        public const string MsoglPath = @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\OpenGLDrivers\MSOGL";

        private readonly IGpuRegistry _registry;

        public DefaultGpuService(IGpuRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            _registry = registry;
        }

        /// <summary>Marks the adapter as the high-performance GPU for DirectX (per-user setting, no restart).</summary>
        public void SetDirectXHighPerformance(GpuAdapter adapter, Action<GpuLogEntry> report)
        {
            if (adapter == null) throw new ArgumentNullException("adapter");
            if (report == null) report = e => { };

            EnsureDxKey(DxGraphicsSettingsKey, report);
            foreach (string name in new[] { "DefaultHighPerfGPUApplicable", "SpecificGPUOptionApplicable" })
            {
                string old = Text(_registry.GetDxValue(DxGraphicsSettingsKey, name));
                _registry.SetDxDword(DxGraphicsSettingsKey, name, 1);
                string now = Text(_registry.GetDxValue(DxGraphicsSettingsKey, name));
                report(GpuLogEntry.ValueChange("GraphicsSettings\\" + name, old, now));
            }

            EnsureDxKey(DxUserGpuPreferencesKey, report);
            string existing = Text(_registry.GetDxValue(DxUserGpuPreferencesKey, "DirectXUserGlobalSettings"));
            var preferences = (existing ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(entry => !IsPreference(entry, "HighPerfAdapter")).ToList();
            preferences.Insert(0, "HighPerfAdapter=" + adapter.DeviceId);
            if (!preferences.Any(entry => IsPreference(entry, "SwapEffectUpgradeEnable")))
                preferences.Add("SwapEffectUpgradeEnable=0");
            string value = string.Join(";", preferences) + ";";
            _registry.SetDxString(DxUserGpuPreferencesKey, "DirectXUserGlobalSettings", value);
            string written = Text(_registry.GetDxValue(DxUserGpuPreferencesKey, "DirectXUserGlobalSettings"));
            report(GpuLogEntry.ValueChange("UserGpuPreferences\\DirectXUserGlobalSettings", existing, written));
        }

        private static bool IsPreference(string entry, string name)
        {
            int separator = entry.IndexOf('=');
            return separator >= 0 && string.Equals(entry.Substring(0, separator).Trim(), name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Makes the chosen adapter's OpenGL ICD the system default (needs a restart to take effect):
        /// writes MSOGL for the 32-bit and 64-bit registry views, then moves every adapter's OpenGL driver
        /// value to the "_OpenGLDriverName" form.
        /// </summary>
        /// <exception cref="ToolkitException">GpuOpenGlMissing when the adapter has no 32-bit and 64-bit ICD.</exception>
        public void SetOpenGlIcd(IEnumerable<GpuAdapter> adapters, GpuAdapter chosen, Action<GpuLogEntry> report)
        {
            if (adapters == null) throw new ArgumentNullException("adapters");
            if (chosen == null) throw new ArgumentNullException("chosen");
            if (report == null) report = e => { };

            if (string.IsNullOrEmpty(chosen.GlPath) || string.IsNullOrEmpty(chosen.GlPath32))
            {
                throw new ToolkitException(ToolkitError.GpuOpenGlMissing,
                    "This GPU has no OpenGL ICD (OpenGLDriverName / OpenGLDriverNameWow missing in the registry).");
            }

            foreach (int view in new[] { 32, 64 })
            {
                bool existed = _registry.GetMsoglValue(view, "DLL") != null || _registry.GetMsoglValue(view, "Version") != null;
                _registry.EnsureMsoglKey(view);
                if (!existed) report(GpuLogEntry.KeyCreated(MsoglPath + " (" + view + "-bit)"));
            }

            SetMsoglString(64, "DLL", chosen.GlPath, report);
            SetMsoglString(32, "DLL", chosen.GlPath32, report);
            foreach (int view in new[] { 32, 64 })
            {
                SetMsoglDword(view, "DriverVersion", 1, report);
                SetMsoglDword(view, "Version", 2, report);
                SetMsoglDword(view, "Flags", 3, report);
            }

            foreach (GpuAdapter a in adapters)
            {
                if (string.IsNullOrEmpty(a.GlPath))
                {
                    report(GpuLogEntry.AdapterSkipped(a));
                    continue;
                }
                report(GpuLogEntry.AdapterSection(a));

                string old = Text(_registry.GetClassValue(a.ClassSubkey, "_OpenGLDriverName"));
                _registry.SetClassString(a.ClassSubkey, "_OpenGLDriverName", a.GlPath);
                report(GpuLogEntry.ValueChange("_OpenGLDriverName", old, a.GlPath));

                if (!string.IsNullOrEmpty(a.GlPath32))
                {
                    old = Text(_registry.GetClassValue(a.ClassSubkey, "_OpenGLDriverNameWow"));
                    _registry.SetClassString(a.ClassSubkey, "_OpenGLDriverNameWow", a.GlPath32);
                    report(GpuLogEntry.ValueChange("_OpenGLDriverNameWow", old, a.GlPath32));
                }

                foreach (string name in new[] { "OpenGLDriverName", "OpenGLDriverNameWow" })
                {
                    object current = _registry.GetClassValue(a.ClassSubkey, name);
                    if (current == null) continue;
                    _registry.DeleteClassValue(a.ClassSubkey, name);
                    report(GpuLogEntry.ValueChange(name, Text(current), null));
                }
            }
        }

        private void EnsureDxKey(string relativeKey, Action<GpuLogEntry> report)
        {
            if (_registry.DxKeyExists(relativeKey)) return;
            _registry.DxCreateKey(relativeKey);
            report(GpuLogEntry.KeyCreated(DxRootPath + "\\" + relativeKey));
        }

        private void SetMsoglString(int view, string name, string value, Action<GpuLogEntry> report)
        {
            string old = Text(_registry.GetMsoglValue(view, name));
            _registry.SetMsoglString(view, name, value);
            report(GpuLogEntry.ValueChange("MSOGL[" + view + "-bit] " + name, old, Text(_registry.GetMsoglValue(view, name))));
        }

        private void SetMsoglDword(int view, string name, int value, Action<GpuLogEntry> report)
        {
            string old = Text(_registry.GetMsoglValue(view, name));
            _registry.SetMsoglDword(view, name, value);
            report(GpuLogEntry.ValueChange("MSOGL[" + view + "-bit] " + name, old, Text(_registry.GetMsoglValue(view, name))));
        }

        /// <summary>A registry value as display text; null when the value does not exist.</summary>
        internal static string Text(object value)
        {
            if (value == null) return null;

            var lines = value as string[];
            if (lines != null) return string.Join(" ", lines);

            var bytes = value as byte[];
            if (bytes != null) return BitConverter.ToString(bytes);

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
    }
}
