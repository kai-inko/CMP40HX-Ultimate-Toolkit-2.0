using System;
using System.Runtime.InteropServices;

namespace Cmp40Hx.Native
{
    /// <summary>
    /// Installs a driver from an INF with UpdateDriverForPlugAndPlayDevicesW (force + non-interactive).
    /// Port of the PowerShell class Cmp40Hx.NativeDriverApi.
    /// </summary>
    public static class NativeDriverApi
    {
        /// <param name="hardwareId">For example PCI\VEN_10DE&amp;DEV_1F0B</param>
        /// <param name="fullInfPath">Full path of the INF file.</param>
        /// <returns>true when Windows asks for a reboot.</returns>
        /// <exception cref="DriverInstallException">The Windows call failed.</exception>
        public static bool ForceInstall(string hardwareId, string fullInfPath)
        {
            if (string.IsNullOrWhiteSpace(hardwareId)) throw new ArgumentException("hardwareId is empty.", "hardwareId");
            if (string.IsNullOrWhiteSpace(fullInfPath)) throw new ArgumentException("fullInfPath is empty.", "fullInfPath");

            bool rebootRequired;
            bool ok = NativeMethods.UpdateDriverForPlugAndPlayDevicesW(
                IntPtr.Zero,
                hardwareId,
                fullInfPath,
                NativeMethods.INSTALLFLAG_FORCE | NativeMethods.INSTALLFLAG_NONINTERACTIVE,
                out rebootRequired);

            if (!ok)
            {
                throw new DriverInstallException(Marshal.GetLastWin32Error(), "UpdateDriverForPlugAndPlayDevices");
            }

            return rebootRequired;
        }
    }
}
