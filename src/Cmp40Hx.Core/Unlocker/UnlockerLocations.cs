using System;
using System.IO;

namespace Cmp40Hx.Core
{
    /// <summary>Where the unlocker programs live and where they leave their files.</summary>
    public sealed class UnlockerLocations
    {
        public const string InstallerFileName = "40HXInstaller.exe";
        public const string CheckerFileName = "40HXCheck.exe";
        public const string UninstallerFileName = "40HXUninstaller.exe";

        public UnlockerLocations(AppPaths paths)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            Directory = paths.UnlockerDirectory;
        }

        public string Directory { get; private set; }
        public string InstallerExe { get { return Path.Combine(Directory, InstallerFileName); } }
        public string CheckerExe { get { return Path.Combine(Directory, CheckerFileName); } }
        public string UninstallerExe { get { return Path.Combine(Directory, UninstallerFileName); } }

        /// <summary>The report 40HXCheck.exe writes: %LOCALAPPDATA%\40HXUnlock\logs\diagnose.txt.</summary>
        public static string DiagnoseFile(string localAppData)
        {
            return Path.Combine(localAppData, "40HXUnlock", "logs", "diagnose.txt");
        }
    }
}
