using System;
using System.Collections.Generic;
using System.IO;
using System.Management;

namespace Cmp40Hx.Core
{
    /// <summary>What Windows reports about the CMP 40HX right now.</summary>
    public sealed class CmpDeviceInfo
    {
        /// <summary>Device instance ID, for example PCI\VEN_10DE&amp;DEV_1F0B&amp;SUBSYS_...\4&amp;...</summary>
        public string InstanceId { get; set; }
        public string Description { get; set; }

        /// <summary>Configuration Manager problem code; 0 means the device works.</summary>
        public int ProblemCode { get; set; }

        /// <summary>false for a fresh install: the card is present but no driver is bound to it.</summary>
        public bool HasDriver { get; set; }

        /// <summary>Published INF name in the driver store, for example oem2.inf.</summary>
        public string PublishedName { get; set; }
        public string Provider { get; set; }

        /// <summary>Driver version as Windows reports it, for example 32.0.16.2101.</summary>
        public string Version { get; set; }
        public DateTime? DriverDate { get; set; }
        public string Signer { get; set; }
    }

    public interface ICmpDeviceProvider
    {
        /// <summary>Returns the CMP 40HX, or null when no device with the CMP 40HX hardware ID exists.</summary>
        CmpDeviceInfo Find();
    }

    /// <summary>
    /// Finds the card through WMI instead of parsing pnputil text, so it also works on Windows
    /// installations that use another display language. Safe to call from a background thread;
    /// a call can take a few seconds.
    /// </summary>
    public sealed class WmiCmpDeviceProvider : ICmpDeviceProvider
    {
        public CmpDeviceInfo Find()
        {
            string instanceId = null;
            string name = null;
            int problem = 0;

            // Every PCI device of NVIDIA; the exact hardware ID is checked in code below.
            using (var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE DeviceID LIKE 'PCI\\\\VEN_10DE%'"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementBaseObject item in results)
                {
                    string id = item["DeviceID"] as string;
                    if (id == null || !id.StartsWith(Cmp40HxConstants.HardwareId, StringComparison.OrdinalIgnoreCase)) continue;

                    instanceId = id;
                    name = item["Name"] as string;
                    object code = item["ConfigManagerErrorCode"];
                    problem = code == null ? 0 : Convert.ToInt32(code);
                    break;
                }
            }

            if (instanceId == null) return null;

            var device = new CmpDeviceInfo
            {
                InstanceId = instanceId,
                Description = string.IsNullOrWhiteSpace(name) ? "CMP 40HX" : name.Trim(),
                ProblemCode = problem,
                PublishedName = string.Empty,
                Provider = string.Empty,
                Version = string.Empty,
                Signer = string.Empty
            };

            string escapedId = instanceId.Replace("\\", "\\\\").Replace("'", "\\'");
            using (var searcher = new ManagementObjectSearcher(
                "SELECT DriverVersion, DriverDate, InfName, Signer, DriverProviderName FROM Win32_PnPSignedDriver WHERE DeviceID = '" + escapedId + "'"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementBaseObject item in results)
                {
                    device.Version = (item["DriverVersion"] as string ?? string.Empty).Trim();
                    device.PublishedName = (item["InfName"] as string ?? string.Empty).Trim();
                    device.Signer = (item["Signer"] as string ?? string.Empty).Trim();
                    device.Provider = (item["DriverProviderName"] as string ?? string.Empty).Trim();
                    device.DriverDate = ParseDate(item["DriverDate"] as string);
                    device.HasDriver = device.Version.Length > 0 || device.PublishedName.Length > 0;
                    break;
                }
            }

            return device;
        }

        private static DateTime? ParseDate(string wmiDate)
        {
            if (string.IsNullOrWhiteSpace(wmiDate)) return null;
            try { return ManagementDateTimeConverter.ToDateTime(wmiDate); }
            catch (ArgumentException) { return null; }
            catch (FormatException) { return null; }
        }
    }

    public static class DriverStore
    {
        /// <summary>
        /// Path of a published INF such as oem2.inf in %WINDIR%\INF, or "" when it is not there.
        /// Reading it directly avoids the very slow DISM scan. Port of Get-DriverStoreInfPath.
        /// </summary>
        public static string GetPublishedInfPath(string publishedName)
        {
            if (string.IsNullOrWhiteSpace(publishedName)) return string.Empty;
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string path = Path.Combine(Path.Combine(windows, "INF"), publishedName);
            return File.Exists(path) ? path : string.Empty;
        }
    }
}
