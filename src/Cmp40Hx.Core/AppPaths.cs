using System;
using System.IO;

namespace Cmp40Hx.Core
{
    /// <summary>Fixed identifiers of the toolkit.</summary>
    public static class Cmp40HxConstants
    {
        /// <summary>Hardware ID of the CMP 40HX. Only this device is supported.</summary>
        public const string HardwareId = @"PCI\VEN_10DE&DEV_1F0B";

        public const string ConfigFileName = "cmp40hx-profiles.json";
        public const string UpdateStateFileName = "cmp40hx-updates.json";
        public const string LogFileName = "cmp40hx-switch.log";
        public const string UnlockerDirectoryName = "cmpunlocker";
        public const string DownloadsDirectoryName = "downloads";
    }

    /// <summary>
    /// Locations of the files the toolkit keeps next to the exe. Same names as the PowerShell version,
    /// so a folder used by one version keeps working with the other.
    /// </summary>
    public sealed class AppPaths
    {
        public AppPaths(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory)) throw new ArgumentException("rootDirectory is empty.", "rootDirectory");
            Root = Path.GetFullPath(rootDirectory);
        }

        public string Root { get; private set; }
        public string ConfigFile { get { return Path.Combine(Root, Cmp40HxConstants.ConfigFileName); } }
        public string UpdateStateFile { get { return Path.Combine(Root, Cmp40HxConstants.UpdateStateFileName); } }
        public string LogFile { get { return Path.Combine(Root, Cmp40HxConstants.LogFileName); } }
        public string UnlockerDirectory { get { return Path.Combine(Root, Cmp40HxConstants.UnlockerDirectoryName); } }
        public string DownloadsDirectory { get { return Path.Combine(Root, Cmp40HxConstants.DownloadsDirectoryName); } }
    }
}
