using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Cmp40Hx.Native
{
    /// <summary>
    /// Closes the message boxes ("#32770" dialogs) shown by a process and its descendants, for example the
    /// "CMP 40HX Unlock Diagnostics" box that 40HXCheck.exe keeps open until OK is pressed. Every call is
    /// asynchronous (PostMessage / ShowWindowAsync), so an unresponsive dialog can never block the caller.
    /// Only dialog-class windows are touched; other windows of the process are left alone.
    /// </summary>
    public static class ProcessDialogCloser
    {
        private const int SW_HIDE = 0;
        private const uint WM_CLOSE = 0x0010;
        private const uint TH32CS_SNAPPROCESS = 0x00000002;
        private const string DialogClass = "#32770";
        private static readonly IntPtr InvalidSnapshot = new IntPtr(-1);

        private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassNameW(IntPtr window, StringBuilder className, int maxCount);

        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32FirstW(IntPtr snapshot, ref PROCESSENTRY32 entry);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32NextW(IntPtr snapshot, ref PROCESSENTRY32 entry);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        /// <summary>Hides, then asks to close, every visible dialog owned by the process tree of <paramref name="rootProcessId"/>. Never blocks, never throws.</summary>
        public static void CloseDialogs(int rootProcessId)
        {
            try
            {
                HashSet<uint> owners = ProcessTree((uint)rootProcessId);
                var className = new StringBuilder(64);
                EnumWindows((window, parameter) =>
                {
                    uint owner;
                    GetWindowThreadProcessId(window, out owner);
                    if (!owners.Contains(owner) || !IsWindowVisible(window)) return true;

                    className.Length = 0;
                    if (GetClassNameW(window, className, className.Capacity) <= 0) return true;
                    if (!string.Equals(className.ToString(), DialogClass, StringComparison.Ordinal)) return true;

                    ShowWindowAsync(window, SW_HIDE);
                    PostMessage(window, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    return true;
                }, IntPtr.Zero);
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException
                                       || ex is MarshalDirectiveException)
            {
            }
        }

        private static HashSet<uint> ProcessTree(uint rootProcessId)
        {
            var tree = new HashSet<uint> { rootProcessId };
            var links = new List<KeyValuePair<uint, uint>>(); // (parent, child)
            IntPtr snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
            if (snapshot == InvalidSnapshot || snapshot == IntPtr.Zero) return tree;
            try
            {
                var entry = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32)) };
                for (bool more = Process32FirstW(snapshot, ref entry); more; more = Process32NextW(snapshot, ref entry))
                    links.Add(new KeyValuePair<uint, uint>(entry.th32ParentProcessID, entry.th32ProcessID));
            }
            finally
            {
                CloseHandle(snapshot);
            }

            bool grew = true;
            while (grew)
            {
                grew = false;
                foreach (KeyValuePair<uint, uint> link in links)
                {
                    if (tree.Contains(link.Key) && tree.Add(link.Value)) grew = true;
                }
            }
            return tree;
        }
    }
}
