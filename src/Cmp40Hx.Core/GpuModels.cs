using System;
using System.Collections.Generic;

namespace Cmp40Hx.Core
{
    /// <summary>A display adapter found in the registry (what the "GPU mặc định" tab lists).</summary>
    public sealed class GpuAdapter
    {
        /// <summary>Four-digit subkey of the display class, for example "0001".</summary>
        public string ClassSubkey { get; set; }

        public string Description { get; set; }

        /// <summary>PCI id without the revision, for example VEN_10DE&amp;DEV_1F82&amp;SUBSYS_12345678.</summary>
        public string DeviceId { get; set; }

        /// <summary>64-bit OpenGL ICD DLL path, or null when the adapter has none.</summary>
        public string GlPath { get; set; }

        /// <summary>32-bit OpenGL ICD DLL path, or null.</summary>
        public string GlPath32 { get; set; }

        public bool HasOpenGl { get { return !string.IsNullOrEmpty(GlPath); } }
    }

    /// <summary>One Enum\PCI instance that points to its driver key, for example "{4d36e968-...}\0001".</summary>
    public sealed class PciDriverBinding
    {
        public string PciKeyName { get; set; }
        public string DriverValue { get; set; }
    }

    public sealed class RegistryChange
    {
        public string Label { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }

        public bool IsUnchanged
        {
            get { return string.Equals(OldValue ?? string.Empty, NewValue ?? string.Empty, StringComparison.Ordinal); }
        }
    }

    public enum GpuLogKind
    {
        /// <summary>A registry key had to be created (Subject = its path).</summary>
        KeyCreated,
        /// <summary>A value was written or deleted (Change is set).</summary>
        ValueChange,
        /// <summary>Start of the work on one adapter (Adapter is set).</summary>
        AdapterSection,
        /// <summary>An adapter was skipped because it has no OpenGL ICD (Adapter is set).</summary>
        AdapterSkipped
    }

    /// <summary>
    /// Structured progress of a GPU change. The UI turns it into text, so Core stays language-neutral.
    /// </summary>
    public sealed class GpuLogEntry
    {
        public GpuLogKind Kind { get; private set; }
        public string Subject { get; private set; }
        public GpuAdapter Adapter { get; private set; }
        public RegistryChange Change { get; private set; }

        public static GpuLogEntry KeyCreated(string path)
        {
            return new GpuLogEntry { Kind = GpuLogKind.KeyCreated, Subject = path };
        }

        public static GpuLogEntry ValueChange(string label, string oldValue, string newValue)
        {
            return new GpuLogEntry
            {
                Kind = GpuLogKind.ValueChange,
                Change = new RegistryChange { Label = label, OldValue = oldValue, NewValue = newValue }
            };
        }

        public static GpuLogEntry AdapterSection(GpuAdapter adapter)
        {
            return new GpuLogEntry { Kind = GpuLogKind.AdapterSection, Adapter = adapter };
        }

        public static GpuLogEntry AdapterSkipped(GpuAdapter adapter)
        {
            return new GpuLogEntry { Kind = GpuLogKind.AdapterSkipped, Adapter = adapter };
        }
    }
}
