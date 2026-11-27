using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Cmp40Hx.Native
{
    /// <summary>One structure-size comparison produced by <see cref="NativeSelfTest"/>.</summary>
    public sealed class StructSizeCheck
    {
        public string Name { get; set; }
        public int Actual { get; set; }
        public int Expected { get; set; }
        public bool Ok { get { return Actual == Expected; } }
    }

    /// <summary>
    /// Hardware-free checks. SetupAPI rejects a structure whose cbSize is wrong (ERROR_INVALID_USER_BUFFER),
    /// so this verifies on the real machine that the marshalled layouts match the 64-bit Windows SDK sizes.
    /// It never touches a device or a driver.
    /// </summary>
    public static class NativeSelfTest
    {
        // Sizes of the 64-bit SetupAPI structures (setupapi.h, wide-character versions).
        private const int ExpectedDevInfoData = 32;
        private const int ExpectedDevInstallParams = 584;
        private const int ExpectedDrvInfoData = 1568;

        public static IList<StructSizeCheck> CheckStructLayouts()
        {
            var list = new List<StructSizeCheck>();
            if (!Environment.Is64BitProcess)
            {
                list.Add(new StructSizeCheck { Name = "Process is not 64-bit", Actual = IntPtr.Size * 8, Expected = 64 });
                return list;
            }

            list.Add(new StructSizeCheck
            {
                Name = "SP_DEVINFO_DATA",
                Actual = Marshal.SizeOf(typeof(NativeMethods.SP_DEVINFO_DATA)),
                Expected = ExpectedDevInfoData
            });
            list.Add(new StructSizeCheck
            {
                Name = "SP_DEVINSTALL_PARAMS",
                Actual = Marshal.SizeOf(typeof(NativeMethods.SP_DEVINSTALL_PARAMS)),
                Expected = ExpectedDevInstallParams
            });
            list.Add(new StructSizeCheck
            {
                Name = "SP_DRVINFO_DATA",
                Actual = Marshal.SizeOf(typeof(NativeMethods.SP_DRVINFO_DATA)),
                Expected = ExpectedDrvInfoData
            });
            return list;
        }
    }
}
