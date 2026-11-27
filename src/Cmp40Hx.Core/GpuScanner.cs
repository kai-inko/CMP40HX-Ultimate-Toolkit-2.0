using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Lists the display adapters. Port of Get-GpuAdapters with one fix: the PowerShell version matched a
    /// PCI device to a display adapter with the wildcard "*\0001", which also matches the "\0001" key of any
    /// OTHER device class (a network card, a USB controller). It then showed that device's PCI id for the GPU.
    /// Here the driver value must be exactly "{display class GUID}\0001".
    /// </summary>
    public sealed class GpuScanner
    {
        public const string DisplayClassGuid = "{4d36e968-e325-11ce-bfc1-08002be10318}";

        private static readonly Regex RevisionSuffix = new Regex(@"&REV_[0-9A-Fa-f]+$", RegexOptions.CultureInvariant);

        private readonly IGpuRegistry _registry;

        public GpuScanner(IGpuRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            _registry = registry;
        }

        public IList<GpuAdapter> Scan()
        {
            // "{class guid}\NNNN" -> PCI device id without the revision.
            var driverToPci = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (PciDriverBinding binding in _registry.GetPciDriverBindings())
            {
                if (string.IsNullOrEmpty(binding.DriverValue) || string.IsNullOrEmpty(binding.PciKeyName)) continue;
                driverToPci[binding.DriverValue] = RevisionSuffix.Replace(binding.PciKeyName, string.Empty);
            }

            var adapters = new List<GpuAdapter>();
            foreach (string sub in _registry.GetDisplayClassSubkeys().OrderBy(s => s, StringComparer.Ordinal))
            {
                string matchingId = AsString(_registry.GetClassValue(sub, "MatchingDeviceId"));
                string description = AsString(_registry.GetClassValue(sub, "DriverDesc"));
                if (string.IsNullOrEmpty(matchingId) || string.IsNullOrEmpty(description)) continue;

                // Class keys of removed devices stay in the registry; only bound PCI devices count.
                string deviceId;
                if (!driverToPci.TryGetValue(DisplayClassGuid + "\\" + sub, out deviceId) || string.IsNullOrEmpty(deviceId)) continue;

                adapters.Add(new GpuAdapter
                {
                    ClassSubkey = sub,
                    Description = description,
                    DeviceId = deviceId,
                    GlPath = FirstNonEmpty(AsString(_registry.GetClassValue(sub, "OpenGLDriverName")),
                                           AsString(_registry.GetClassValue(sub, "_OpenGLDriverName"))),
                    GlPath32 = FirstNonEmpty(AsString(_registry.GetClassValue(sub, "OpenGLDriverNameWow")),
                                             AsString(_registry.GetClassValue(sub, "_OpenGLDriverNameWow")))
                });
            }
            return adapters;
        }

        /// <summary>A registry value as one string: REG_SZ as is, REG_MULTI_SZ as its first non-empty line.</summary>
        internal static string AsString(object value)
        {
            var text = value as string;
            if (text != null) return text;

            var lines = value as string[];
            if (lines != null) return lines.FirstOrDefault(l => !string.IsNullOrEmpty(l));

            return null;
        }

        private static string FirstNonEmpty(string a, string b)
        {
            return !string.IsNullOrEmpty(a) ? a : (!string.IsNullOrEmpty(b) ? b : null);
        }
    }
}
