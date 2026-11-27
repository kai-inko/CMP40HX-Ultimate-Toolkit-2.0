using System;
using System.IO;
using Microsoft.Win32;

namespace Cmp40Hx.Core
{
    /// <summary>What the driver does when the unlock needs it to reload (registry value DriverStrategy).</summary>
    public enum DriverStrategy
    {
        Unload = 0,
        Retry = 1,
        Watchdog = 2
    }

    /// <summary>The unlocker policy kept in HKLM\SOFTWARE\40HXUnlock.</summary>
    public sealed class UnlockPolicy
    {
        public const int MaxRetryCount = 12;
        public const int MinIntervalMinutes = 1;
        public const int MaxIntervalMinutes = 240;

        public DriverStrategy Strategy { get; set; }
        public bool Gen2AutoHard { get; set; }
        public int RetryCount { get; set; }
        public int RetryIntervalMinutes { get; set; }

        public static UnlockPolicy Default()
        {
            return new UnlockPolicy { Strategy = DriverStrategy.Unload, Gen2AutoHard = false, RetryCount = 3, RetryIntervalMinutes = 1 };
        }

        public static int ClampRetryCount(int value) { return Math.Min(MaxRetryCount, Math.Max(0, value)); }
        public static int ClampInterval(int value) { return Math.Min(MaxIntervalMinutes, Math.Max(MinIntervalMinutes, value)); }
    }

    /// <summary>The registry key of the unlocker. A missing value reads as the given default.</summary>
    public interface IUnlockPolicyRegistry
    {
        bool KeyExists();
        int GetDword(string name, int defaultValue);
        /// <summary>Writes the value and creates the key when it is missing.</summary>
        void SetDword(string name, int value);
    }

    public sealed class UnlockPolicyStore
    {
        public const string StrategyValue = "DriverStrategy";
        public const string AutoHardValue = "Gen2AutoHard";
        public const string RetryCountValue = "Gen2RetryCount";
        public const string IntervalValue = "Gen2RetryIntervalMin";

        private readonly IUnlockPolicyRegistry _registry;

        public UnlockPolicyStore(IUnlockPolicyRegistry registry)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            _registry = registry;
        }

        public UnlockPolicy Load()
        {
            var policy = new UnlockPolicy();
            switch (_registry.GetDword(StrategyValue, 0))
            {
                case 1: policy.Strategy = DriverStrategy.Retry; break;
                case 2: policy.Strategy = DriverStrategy.Watchdog; break;
                default: policy.Strategy = DriverStrategy.Unload; break;
            }
            policy.Gen2AutoHard = _registry.GetDword(AutoHardValue, 0) != 0;
            policy.RetryCount = UnlockPolicy.ClampRetryCount(_registry.GetDword(RetryCountValue, 3));
            policy.RetryIntervalMinutes = UnlockPolicy.ClampInterval(_registry.GetDword(IntervalValue, 1));
            return policy;
        }

        /// <summary>Saves the policy. Throws when the registry refuses the write.</summary>
        public void Save(UnlockPolicy policy)
        {
            if (policy == null) throw new ArgumentNullException("policy");
            _registry.SetDword(StrategyValue, (int)policy.Strategy);
            _registry.SetDword(AutoHardValue, policy.Gen2AutoHard ? 1 : 0);
            _registry.SetDword(RetryCountValue, UnlockPolicy.ClampRetryCount(policy.RetryCount));
            _registry.SetDword(IntervalValue, UnlockPolicy.ClampInterval(policy.RetryIntervalMinutes));
        }
    }

    public sealed class WindowsUnlockPolicyRegistry : IUnlockPolicyRegistry
    {
        private const string KeyPath = @"SOFTWARE\40HXUnlock";

        public bool KeyExists()
        {
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey key = baseKey.OpenSubKey(KeyPath, false))
            {
                return key != null;
            }
        }

        public int GetDword(string name, int defaultValue)
        {
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey key = baseKey.OpenSubKey(KeyPath, false))
            {
                if (key == null) return defaultValue;
                object value = key.GetValue(name, null);
                if (value == null) return defaultValue;
                try { return Convert.ToInt32(value); }
                catch (FormatException) { return defaultValue; }
                catch (OverflowException) { return defaultValue; }
                catch (InvalidCastException) { return defaultValue; }
            }
        }

        public void SetDword(string name, int value)
        {
            using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (RegistryKey key = baseKey.CreateSubKey(KeyPath))
            {
                key.SetValue(name, value, RegistryValueKind.DWord);
            }
        }
    }

    /// <summary>
    /// Is the unlocker installed? True when its registry key exists, or a Gen2 driver backup is on disk,
    /// or the Gen2 scheduled task file exists (the task file is checked on disk because schtasks can misreport).
    /// </summary>
    public sealed class UnlockerInstallDetector
    {
        public const string TaskName = "40HX PCIe Gen2 Bring-up";
        private static readonly string[] BackupDrivers = { "ThrottleStop.sys", "WinRing0x64.sys" };

        private readonly IUnlockPolicyRegistry _registry;
        private readonly string _programData;
        private readonly string _systemRoot;

        public UnlockerInstallDetector(IUnlockPolicyRegistry registry, string programData, string systemRoot)
        {
            if (registry == null) throw new ArgumentNullException("registry");
            _registry = registry;
            _programData = programData;
            _systemRoot = systemRoot;
        }

        public bool IsInstalled()
        {
            return _registry.KeyExists() || HasDriverBackup() || HasGen2Task();
        }

        public bool HasGen2Task()
        {
            return File.Exists(Path.Combine(_systemRoot, "System32", "Tasks", TaskName));
        }

        public bool HasDriverBackup()
        {
            string dir = Path.Combine(_programData, "40HXUnlock", "drivers");
            foreach (string name in BackupDrivers)
            {
                var info = new FileInfo(Path.Combine(dir, name));
                if (info.Exists && info.Length > 0) return true;
            }
            return false;
        }
    }
}
