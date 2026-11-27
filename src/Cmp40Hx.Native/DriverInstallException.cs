using System;
using System.ComponentModel;
using System.Globalization;

namespace Cmp40Hx.Native
{
    /// <summary>
    /// SetupAPI error codes that Win32Exception cannot name (they are 0xE000xxxx, not Win32 codes).
    /// Values taken from setupapi.h; verify against the Windows SDK before relying on new entries.
    /// </summary>
    public static class SetupApiErrors
    {
        public const uint DriverStoreAddFailed = 0xE0000249;   // ERROR_DRIVER_STORE_ADD_FAILED
        public const uint DeviceInstallBlocked = 0xE000024A;   // ERROR_DEVICE_INSTALL_BLOCKED
        public const uint DriverInstallBlocked = 0xE000024B;   // ERROR_DRIVER_INSTALL_BLOCKED

        /// <summary>Returns the symbolic name for known codes, otherwise null.</summary>
        public static string GetName(uint code)
        {
            switch (code)
            {
                case DriverStoreAddFailed: return "ERROR_DRIVER_STORE_ADD_FAILED";
                case DeviceInstallBlocked: return "ERROR_DEVICE_INSTALL_BLOCKED";
                case DriverInstallBlocked: return "ERROR_DRIVER_INSTALL_BLOCKED";
                default: return null;
            }
        }
    }

    /// <summary>
    /// Thrown when a SetupAPI / newdev call fails. The message is language-neutral (English + hex code);
    /// the UI layer maps <see cref="ErrorCodeUnsigned"/> to a localized message.
    /// </summary>
    public sealed class DriverInstallException : Win32Exception
    {
        public string Operation { get; private set; }

        /// <summary>The error code as the unsigned value shown in logs, for example 0xE000024B.</summary>
        public uint ErrorCodeUnsigned
        {
            get { return unchecked((uint)NativeErrorCode); }
        }

        public DriverInstallException(int errorCode, string operation)
            : base(errorCode, BuildMessage(errorCode, operation))
        {
            Operation = operation;
        }

        private static string BuildMessage(int errorCode, string operation)
        {
            uint code = unchecked((uint)errorCode);
            string name = SetupApiErrors.GetName(code);
            string text = name ?? new Win32Exception(errorCode).Message;
            return operation + " failed: " + text + " (0x" + code.ToString("X8", CultureInfo.InvariantCulture) + ")";
        }
    }
}
