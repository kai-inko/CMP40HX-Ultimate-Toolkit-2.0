using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Cmp40Hx.Core.Tests
{
    /// <summary>In-memory <see cref="IGpuRegistry"/>: a missing key or value reads as null, like the real registry.</summary>
    internal sealed class FakeGpuRegistry : IGpuRegistry
    {
        public readonly Dictionary<string, Dictionary<string, object>> Class =
            new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
        public readonly List<PciDriverBinding> Pci = new List<PciDriverBinding>();
        public readonly Dictionary<string, Dictionary<string, object>> Dx =
            new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<int, Dictionary<string, object>> Msogl = new Dictionary<int, Dictionary<string, object>>();

        public void AddAdapter(string sub, string description, string pciKey, string openGl = null, string openGlWow = null,
                               string classGuid = GpuScanner.DisplayClassGuid)
        {
            var values = new Dictionary<string, object>
            {
                { "MatchingDeviceId", "pci\\ven_10de&dev_1f0b" },
                { "DriverDesc", description }
            };
            if (openGl != null) values["OpenGLDriverName"] = openGl;
            if (openGlWow != null) values["OpenGLDriverNameWow"] = openGlWow;
            Class[sub] = values;
            Pci.Add(new PciDriverBinding { PciKeyName = pciKey, DriverValue = classGuid + "\\" + sub });
        }

        public IList<string> GetDisplayClassSubkeys() { return Class.Keys.ToList(); }

        public object GetClassValue(string subkey, string name)
        {
            Dictionary<string, object> values;
            object value;
            return Class.TryGetValue(subkey, out values) && values.TryGetValue(name, out value) ? value : null;
        }

        public void SetClassString(string subkey, string name, string value) { Class[subkey][name] = value; }
        public void DeleteClassValue(string subkey, string name) { Class[subkey].Remove(name); }
        public IList<PciDriverBinding> GetPciDriverBindings() { return Pci; }

        public bool DxKeyExists(string relativeKey) { return Dx.ContainsKey(relativeKey); }
        public void DxCreateKey(string relativeKey) { Dx[relativeKey] = new Dictionary<string, object>(); }

        public object GetDxValue(string relativeKey, string name)
        {
            Dictionary<string, object> values;
            object value;
            return Dx.TryGetValue(relativeKey, out values) && values.TryGetValue(name, out value) ? value : null;
        }

        public void SetDxDword(string relativeKey, string name, int value) { Dx[relativeKey][name] = value; }
        public void SetDxString(string relativeKey, string name, string value) { Dx[relativeKey][name] = value; }

        public object GetMsoglValue(int view, string name)
        {
            Dictionary<string, object> values;
            object value;
            return Msogl.TryGetValue(view, out values) && values.TryGetValue(name, out value) ? value : null;
        }

        public void EnsureMsoglKey(int view)
        {
            if (!Msogl.ContainsKey(view)) Msogl[view] = new Dictionary<string, object>();
        }

        public void SetMsoglString(int view, string name, string value) { EnsureMsoglKey(view); Msogl[view][name] = value; }
        public void SetMsoglDword(int view, string name, int value) { EnsureMsoglKey(view); Msogl[view][name] = value; }
    }

    public class GpuTests
    {
        private const string Nvidia = "VEN_10DE&DEV_1F0B&SUBSYS_12345678";
        private const string Intel = "VEN_8086&DEV_3E92&SUBSYS_87654321";

        private static FakeGpuRegistry TwoGpus()
        {
            var reg = new FakeGpuRegistry();
            reg.AddAdapter("0000", "Intel UHD", Intel + "&REV_00", @"C:\Windows\System32\igxprd64.dll", @"C:\Windows\SysWOW64\igxprd32.dll");
            reg.AddAdapter("0001", "NVIDIA CMP 40HX", Nvidia + "&REV_A1", @"C:\Windows\System32\nvoglv64.dll", @"C:\Windows\SysWOW64\nvoglv32.dll");
            return reg;
        }

        // ---- GpuScanner ----

        [Fact]
        public void Scan_ListsBoundAdaptersWithoutRevisionSuffix()
        {
            IList<GpuAdapter> adapters = new GpuScanner(TwoGpus()).Scan();

            Assert.Equal(2, adapters.Count);
            GpuAdapter nvidia = adapters.Single(a => a.ClassSubkey == "0001");
            Assert.Equal("NVIDIA CMP 40HX", nvidia.Description);
            Assert.Equal(Nvidia, nvidia.DeviceId);
            Assert.True(nvidia.HasOpenGl);
        }

        [Fact]
        public void Scan_IgnoresPciDeviceBoundToAnotherClassWithTheSameSubkey()
        {
            // The PowerShell wildcard "*\0001" also matched the "\0001" key of a network card and showed its PCI id.
            var reg = new FakeGpuRegistry();
            reg.AddAdapter("0001", "NVIDIA CMP 40HX", Nvidia + "&REV_A1");
            reg.Pci.Insert(0, new PciDriverBinding { PciKeyName = "VEN_8086&DEV_15F3&SUBSYS_00000000&REV_03", DriverValue = "{4d36e972-e325-11ce-bfc1-08002be10318}\\0001" });

            GpuAdapter adapter = new GpuScanner(reg).Scan().Single();

            Assert.Equal(Nvidia, adapter.DeviceId);
        }

        [Fact]
        public void Scan_SkipsClassKeyOfRemovedDevice()
        {
            var reg = TwoGpus();
            reg.Pci.RemoveAll(b => b.DriverValue.EndsWith("\\0000"));

            IList<GpuAdapter> adapters = new GpuScanner(reg).Scan();

            Assert.Equal("0001", adapters.Single().ClassSubkey);
        }

        [Fact]
        public void Scan_SkipsKeysWithoutDescriptionOrMatchingId()
        {
            var reg = TwoGpus();
            reg.Class["0001"].Remove("DriverDesc");

            Assert.Equal("0000", new GpuScanner(reg).Scan().Single().ClassSubkey);
        }

        [Fact]
        public void Scan_FallsBackToUnderscoreOpenGlNamesAndMultiSz()
        {
            var reg = new FakeGpuRegistry();
            reg.AddAdapter("0001", "NVIDIA CMP 40HX", Nvidia + "&REV_A1");
            reg.Class["0001"]["_OpenGLDriverName"] = new[] { "", @"C:\Windows\System32\nvoglv64.dll" };
            reg.Class["0001"]["_OpenGLDriverNameWow"] = @"C:\Windows\SysWOW64\nvoglv32.dll";

            GpuAdapter adapter = new GpuScanner(reg).Scan().Single();

            Assert.Equal(@"C:\Windows\System32\nvoglv64.dll", adapter.GlPath);
            Assert.Equal(@"C:\Windows\SysWOW64\nvoglv32.dll", adapter.GlPath32);
        }

        // ---- DirectX ----

        [Fact]
        public void DirectX_CreatesKeysAndWritesHighPerformanceAdapter()
        {
            var reg = TwoGpus();
            GpuAdapter nvidia = new GpuScanner(reg).Scan().Single(a => a.ClassSubkey == "0001");
            var log = new List<GpuLogEntry>();

            new DefaultGpuService(reg).SetDirectXHighPerformance(nvidia, log.Add);

            Assert.Equal(1, reg.GetDxValue("GraphicsSettings", "DefaultHighPerfGPUApplicable"));
            Assert.Equal(1, reg.GetDxValue("GraphicsSettings", "SpecificGPUOptionApplicable"));
            Assert.Equal("HighPerfAdapter=" + Nvidia + ";SwapEffectUpgradeEnable=0;",
                reg.GetDxValue("UserGpuPreferences", "DirectXUserGlobalSettings"));
            Assert.Equal(2, log.Count(e => e.Kind == GpuLogKind.KeyCreated));
            Assert.Equal(3, log.Count(e => e.Kind == GpuLogKind.ValueChange));
        }

        [Fact]
        public void DirectX_KeepsSwapEffectUpgradeWhenAlreadyEnabled()
        {
            var reg = TwoGpus();
            reg.DxCreateKey("UserGpuPreferences");
            reg.SetDxString("UserGpuPreferences", "DirectXUserGlobalSettings", "SwapEffectUpgradeEnable=1;");
            GpuAdapter nvidia = new GpuScanner(reg).Scan().Single(a => a.ClassSubkey == "0001");

            new DefaultGpuService(reg).SetDirectXHighPerformance(nvidia, null);

            Assert.Equal("HighPerfAdapter=" + Nvidia + ";SwapEffectUpgradeEnable=1;",
                reg.GetDxValue("UserGpuPreferences", "DirectXUserGlobalSettings"));
        }

        [Fact]
        public void DirectX_ReplacesOnlyAdapterPreferenceAndKeepsOtherEntries()
        {
            var reg = TwoGpus();
            reg.DxCreateKey("UserGpuPreferences");
            reg.SetDxString("UserGpuPreferences", "DirectXUserGlobalSettings",
                "highperfadapter=old;FutureFlag=3;SwapEffectUpgradeEnable=0;HighPerfAdapter=older;");
            var nvidia = new GpuScanner(reg).Scan().Single(a => a.ClassSubkey == "0001");

            new DefaultGpuService(reg).SetDirectXHighPerformance(nvidia, null);

            Assert.Equal("HighPerfAdapter=" + Nvidia + ";FutureFlag=3;SwapEffectUpgradeEnable=0;",
                reg.GetDxValue("UserGpuPreferences", "DirectXUserGlobalSettings"));
        }

        [Fact]
        public void DirectX_ReportsOldAndNewValue()
        {
            var reg = TwoGpus();
            reg.DxCreateKey("GraphicsSettings");
            reg.SetDxDword("GraphicsSettings", "DefaultHighPerfGPUApplicable", 0);
            GpuAdapter nvidia = new GpuScanner(reg).Scan().Single(a => a.ClassSubkey == "0001");
            var log = new List<GpuLogEntry>();

            new DefaultGpuService(reg).SetDirectXHighPerformance(nvidia, log.Add);

            RegistryChange change = log.Single(e => e.Kind == GpuLogKind.ValueChange
                                                    && e.Change.Label == "GraphicsSettings\\DefaultHighPerfGPUApplicable").Change;
            Assert.Equal("0", change.OldValue);
            Assert.Equal("1", change.NewValue);
            Assert.False(change.IsUnchanged);
        }

        // ---- OpenGL ----

        [Fact]
        public void OpenGl_WritesMsoglForBothViews()
        {
            var reg = TwoGpus();
            IList<GpuAdapter> adapters = new GpuScanner(reg).Scan();
            GpuAdapter nvidia = adapters.Single(a => a.ClassSubkey == "0001");

            new DefaultGpuService(reg).SetOpenGlIcd(adapters, nvidia, null);

            Assert.Equal(nvidia.GlPath, reg.GetMsoglValue(64, "DLL"));
            Assert.Equal(nvidia.GlPath32, reg.GetMsoglValue(32, "DLL"));
            foreach (int view in new[] { 32, 64 })
            {
                Assert.Equal(1, reg.GetMsoglValue(view, "DriverVersion"));
                Assert.Equal(2, reg.GetMsoglValue(view, "Version"));
                Assert.Equal(3, reg.GetMsoglValue(view, "Flags"));
            }
        }

        [Fact]
        public void OpenGl_MovesEveryAdapterToUnderscoreNames()
        {
            var reg = TwoGpus();
            IList<GpuAdapter> adapters = new GpuScanner(reg).Scan();
            GpuAdapter nvidia = adapters.Single(a => a.ClassSubkey == "0001");

            new DefaultGpuService(reg).SetOpenGlIcd(adapters, nvidia, null);

            foreach (string sub in new[] { "0000", "0001" })
            {
                Assert.NotNull(reg.GetClassValue(sub, "_OpenGLDriverName"));
                Assert.NotNull(reg.GetClassValue(sub, "_OpenGLDriverNameWow"));
                Assert.Null(reg.GetClassValue(sub, "OpenGLDriverName"));
                Assert.Null(reg.GetClassValue(sub, "OpenGLDriverNameWow"));
            }
        }

        [Fact]
        public void OpenGl_SkipsAdapterWithoutIcdAndReportsIt()
        {
            var reg = TwoGpus();
            reg.AddAdapter("0002", "Basic Display", "VEN_1414&DEV_008C&REV_00");
            IList<GpuAdapter> adapters = new GpuScanner(reg).Scan();
            GpuAdapter nvidia = adapters.Single(a => a.ClassSubkey == "0001");
            var log = new List<GpuLogEntry>();

            new DefaultGpuService(reg).SetOpenGlIcd(adapters, nvidia, log.Add);

            Assert.Equal("0002", log.Single(e => e.Kind == GpuLogKind.AdapterSkipped).Adapter.ClassSubkey);
            Assert.Null(reg.GetClassValue("0002", "_OpenGLDriverName"));
        }

        [Fact]
        public void OpenGl_ThrowsAndWritesNothingWhenChosenAdapterHasNo32BitIcd()
        {
            var reg = new FakeGpuRegistry();
            reg.AddAdapter("0001", "NVIDIA CMP 40HX", Nvidia + "&REV_A1", @"C:\Windows\System32\nvoglv64.dll");
            IList<GpuAdapter> adapters = new GpuScanner(reg).Scan();

            var ex = Assert.Throws<ToolkitException>(() =>
                new DefaultGpuService(reg).SetOpenGlIcd(adapters, adapters[0], null));

            Assert.Equal(ToolkitError.GpuOpenGlMissing, ex.Error);
            Assert.Empty(reg.Msogl);
            Assert.Null(reg.GetClassValue("0001", "_OpenGLDriverName"));
        }

        [Fact]
        public void OpenGl_ReportsKeyCreationOnlyWhenMsoglKeyWasMissing()
        {
            var reg = TwoGpus();
            reg.EnsureMsoglKey(64);
            reg.SetMsoglString(64, "DLL", "old.dll");
            IList<GpuAdapter> adapters = new GpuScanner(reg).Scan();
            var log = new List<GpuLogEntry>();

            new DefaultGpuService(reg).SetOpenGlIcd(adapters, adapters.Single(a => a.ClassSubkey == "0001"), log.Add);

            GpuLogEntry created = log.Single(e => e.Kind == GpuLogKind.KeyCreated);
            Assert.Contains("32-bit", created.Subject);
        }
    }
}
