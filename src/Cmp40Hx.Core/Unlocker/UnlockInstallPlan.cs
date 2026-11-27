using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Cmp40Hx.Core
{
    /// <summary>One thing "Cài đặt các mục đã chọn" can do, in the order the PowerShell version ran them.</summary>
    public enum UnlockStep
    {
        EnableGsp,
        UnlockRebar,
        RegisterGen2Autostart,
        DisableFastStartup,
        DisablePcieLinkPowerSaving,
        EnableHighPerformancePlan,
        DisableDefenderRealtime
    }

    /// <summary>The checkboxes of the tab "Quản lý Unlocker".</summary>
    public sealed class UnlockSelection
    {
        public bool Gsp { get; set; }
        public bool Rebar { get; set; }
        public bool Autostart { get; set; }
        public bool FastStartup { get; set; }
        public bool PcieLinkPowerSaving { get; set; }
        public bool HighPerformance { get; set; }
        public bool Defender { get; set; }
        public bool Drivers { get; set; }
        public bool Efi { get; set; }

        /// <summary>The first-run defaults of the tab (the boxes that are ticked when it opens).</summary>
        public static UnlockSelection Defaults()
        {
            return new UnlockSelection
            {
                Gsp = true, Rebar = true, Autostart = true, Defender = true,
                Efi = true, Drivers = true, HighPerformance = true,
                FastStartup = false, PcieLinkPowerSaving = false
            };
        }

        public bool Any
        {
            get
            {
                return Gsp || Rebar || Autostart || FastStartup || PcieLinkPowerSaving
                       || HighPerformance || Defender || Drivers || Efi;
            }
        }

        /// <summary>The installer has no option for the Gen2 drivers and the EFI entry; only the full install does them.</summary>
        public bool NeedsFullInstall { get { return Drivers || Efi; } }
    }

    public static class UnlockInstallPlan
    {
        /// <summary>Steps that "Cài đặt các mục đã chọn" runs (without the Drivers / EFI boxes, see NeedsFullInstall).</summary>
        public static IList<UnlockStep> Build(UnlockSelection selection)
        {
            if (selection == null) throw new ArgumentNullException("selection");
            var steps = new List<UnlockStep>();
            if (selection.Gsp) steps.Add(UnlockStep.EnableGsp);
            if (selection.Rebar) steps.Add(UnlockStep.UnlockRebar);
            if (selection.Autostart) steps.Add(UnlockStep.RegisterGen2Autostart);
            if (selection.FastStartup) steps.Add(UnlockStep.DisableFastStartup);
            if (selection.PcieLinkPowerSaving) steps.Add(UnlockStep.DisablePcieLinkPowerSaving);
            if (selection.HighPerformance) steps.Add(UnlockStep.EnableHighPerformancePlan);
            if (selection.Defender) steps.Add(UnlockStep.DisableDefenderRealtime);
            return steps;
        }

        /// <summary>Installer arguments of the steps that call 40HXInstaller.exe; null for the Windows power/Defender steps.</summary>
        public static string[] InstallerArguments(UnlockStep step)
        {
            switch (step)
            {
                case UnlockStep.EnableGsp: return new[] { "-gspensure", "-y" };
                case UnlockStep.UnlockRebar: return new[] { "-rebar", "-y" };
                case UnlockStep.RegisterGen2Autostart: return new[] { "-task", "-y" };
                default: return null;
            }
        }

        /// <summary>Arguments of the full install and uninstall: "-y" stops the program's own English pop-up.</summary>
        public static readonly string[] FullInstallArguments = { "-y" };

        /// <summary>Arguments of "Chạy Gen2 ngay bây giờ": one Gen2 bring-up for this session only.</summary>
        public static readonly string[] Gen2RunArguments = { "-gen2" };
    }

    /// <summary>The Windows settings steps. Each throws <see cref="InvalidOperationException"/> with the reason when it fails.</summary>
    public static class WindowsPowerSteps
    {
        private const string PowerKey = @"SYSTEM\CurrentControlSet\Control\Session Manager\Power";
        private const int TimeoutMs = 60000;

        public static void Run(UnlockStep step)
        {
            switch (step)
            {
                case UnlockStep.DisableFastStartup:
                    using (RegistryKey baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                    using (RegistryKey key = baseKey.CreateSubKey(PowerKey))
                    {
                        key.SetValue("HiberbootEnabled", 0, RegistryValueKind.DWord);
                    }
                    break;

                case UnlockStep.DisablePcieLinkPowerSaving:
                    Exec("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 0");
                    Exec("powercfg", "/setdcvalueindex SCHEME_CURRENT SUB_PCIEXPRESS ASPM 0");
                    Exec("powercfg", "/setactive SCHEME_CURRENT");
                    break;

                case UnlockStep.EnableHighPerformancePlan:
                    Exec("powercfg", "/setactive SCHEME_MIN");
                    break;

                case UnlockStep.DisableDefenderRealtime:
                    Exec("powershell.exe", "-NoProfile -NonInteractive -Command \"Set-MpPreference -DisableRealtimeMonitoring $true\"");
                    break;

                default:
                    throw new ArgumentException("Step is not a Windows settings step: " + step, "step");
            }
        }

        /// <summary>True when Defender real-time protection is on. Throws <see cref="InvalidOperationException"/> when Defender cannot be queried (for example another antivirus owns it).</summary>
        public static bool IsDefenderRealtimeEnabled()
        {
            string output = Exec("powershell.exe", "-NoProfile -NonInteractive -Command \"(Get-MpComputerStatus).RealTimeProtectionEnabled\"");
            return string.Equals(output.Trim(), "True", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Turns Defender real-time protection back on (undoes <see cref="UnlockStep.DisableDefenderRealtime"/>).</summary>
        public static void EnableDefenderRealtime()
        {
            Exec("powershell.exe", "-NoProfile -NonInteractive -Command \"Set-MpPreference -DisableRealtimeMonitoring $false\"");
        }

        private static string Exec(string file, string arguments)
        {
            var info = new ProcessStartInfo
            {
                FileName = file == "powercfg" ? Path.Combine(Environment.SystemDirectory, "powercfg.exe") : file,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (Process p = Process.Start(info))
            {
                var output = p.StandardOutput.ReadToEndAsync();
                var error = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(TimeoutMs))
                {
                    try { p.Kill(); } catch (InvalidOperationException) { }
                    throw new InvalidOperationException(file + " did not finish in " + (TimeoutMs / 1000) + " s.");
                }
                if (p.ExitCode != 0)
                {
                    string detail = (error.GetAwaiter().GetResult() + " " + output.GetAwaiter().GetResult()).Trim();
                    throw new InvalidOperationException(file + " " + arguments + " failed (exit " + p.ExitCode + ")"
                                                        + (detail.Length > 0 ? ": " + detail : "."));
                }
                return output.GetAwaiter().GetResult();
            }
        }
    }
}
