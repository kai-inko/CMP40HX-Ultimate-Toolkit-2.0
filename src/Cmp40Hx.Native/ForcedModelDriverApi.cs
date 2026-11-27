using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using static Cmp40Hx.Native.NativeMethods;

namespace Cmp40Hx.Native
{
    /// <summary>
    /// Installs one specific model from an INF (used by the "Game" profile to present the card as another model).
    /// Port of the PowerShell class Cmp40Hx.ForcedModelDriverApi.
    /// </summary>
    public static class ForcedModelDriverApi
    {
        private static void ThrowLastError(string operation)
        {
            throw new DriverInstallException(Marshal.GetLastWin32Error(), operation);
        }

        private static IntPtr BuildSingleInfList(string instanceId, string infPath, out SP_DEVINFO_DATA device)
        {
            IntPtr set = SetupDiCreateDeviceInfoList(IntPtr.Zero, IntPtr.Zero);
            if (set == InvalidHandleValue) ThrowLastError("SetupDiCreateDeviceInfoList");

            device = new SP_DEVINFO_DATA();
            device.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
            try
            {
                if (!SetupDiOpenDeviceInfoW(set, instanceId, IntPtr.Zero, 0, ref device)) ThrowLastError("SetupDiOpenDeviceInfo");

                SP_DEVINSTALL_PARAMS parameters = new SP_DEVINSTALL_PARAMS();
                parameters.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINSTALL_PARAMS));
                if (!SetupDiGetDeviceInstallParamsW(set, ref device, ref parameters)) ThrowLastError("SetupDiGetDeviceInstallParams");
                parameters.Flags |= DI_SHOWALL | DI_ENUMSINGLEINF | DI_QUIETINSTALL;
                parameters.FlagsEx |= DI_FLAGSEX_ALLOWEXCLUDEDDRVS;
                parameters.DriverPath = infPath;
                if (!SetupDiSetDeviceInstallParamsW(set, ref device, ref parameters)) ThrowLastError("SetupDiSetDeviceInstallParams");
                if (!SetupDiBuildDriverInfoList(set, ref device, SPDIT_CLASSDRIVER)) ThrowLastError("SetupDiBuildDriverInfoList");
                return set;
            }
            catch
            {
                SetupDiDestroyDeviceInfoList(set);
                throw;
            }
        }

        private static SP_DRVINFO_DATA FindModel(IntPtr set, ref SP_DEVINFO_DATA device, string modelName)
        {
            for (uint index = 0; ; index++)
            {
                SP_DRVINFO_DATA driver = new SP_DRVINFO_DATA();
                driver.cbSize = (uint)Marshal.SizeOf(typeof(SP_DRVINFO_DATA));
                if (!SetupDiEnumDriverInfoW(set, ref device, SPDIT_CLASSDRIVER, index, ref driver))
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error == ERROR_NO_MORE_ITEMS) break;
                    throw new DriverInstallException(error, "SetupDiEnumDriverInfo");
                }
                if (string.Equals(driver.Description, modelName, StringComparison.OrdinalIgnoreCase)) return driver;
            }
            throw new InvalidOperationException("The selected INF does not contain model: " + modelName);
        }

        /// <summary>true when the INF lists a model with this exact name for the given device instance.</summary>
        public static bool ContainsModel(string instanceId, string infPath, string modelName)
        {
            SP_DEVINFO_DATA device;
            IntPtr set = BuildSingleInfList(instanceId, infPath, out device);
            try
            {
                FindModel(set, ref device, modelName);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            finally
            {
                SetupDiDestroyDriverInfoList(set, ref device, SPDIT_CLASSDRIVER);
                SetupDiDestroyDeviceInfoList(set);
            }
        }

        /// <returns>true when Windows asks for a reboot.</returns>
        /// <exception cref="InvalidOperationException">The INF has no model with that name.</exception>
        /// <exception cref="DriverInstallException">A Windows call failed.</exception>
        public static bool ForceInstallModel(string instanceId, string infPath, string modelName)
        {
            SP_DEVINFO_DATA device;
            IntPtr set = BuildSingleInfList(instanceId, infPath, out device);
            try
            {
                SP_DRVINFO_DATA driver = FindModel(set, ref device, modelName);
                if (!SetupDiSetSelectedDriverW(set, ref device, ref driver)) ThrowLastError("SetupDiSetSelectedDriver");
                bool rebootRequired;
                if (!DiInstallDevice(IntPtr.Zero, set, ref device, ref driver, 0, out rebootRequired)) ThrowLastError("DiInstallDevice");
                return rebootRequired;
            }
            finally
            {
                SetupDiDestroyDriverInfoList(set, ref device, SPDIT_CLASSDRIVER);
                SetupDiDestroyDeviceInfoList(set);
            }
        }
    }
}
