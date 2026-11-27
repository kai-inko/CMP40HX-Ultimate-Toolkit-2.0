using System;
using System.IO;

namespace Cmp40Hx.Core
{
    public static class CompatibleDriverPackage
    {
        public static ResolvedDriver Resolve(string inf)
        {
            if (string.IsNullOrWhiteSpace(inf) || !Path.IsPathRooted(inf)
                || !string.Equals(Path.GetExtension(inf), ".inf", StringComparison.OrdinalIgnoreCase)
                || !File.Exists(inf) || !InfFile.IsDisplayClass(inf) || !InfFile.SupportsCmp40Hx(inf))
                return null;

            string version = InfFile.GetDriverVersion(inf);
            if (string.IsNullOrWhiteSpace(version)) return null;
            return new ResolvedDriver { InfPath = Path.GetFullPath(inf), Version = version,
                Folder = DriverFolderResolver.GetFolderFromInf(Path.GetFullPath(inf)) };
        }

        // The Windows version alone cannot identify two profiles backed by the same version.
        public static DriverProfile Suggest(DriverStatus status, ResolvedDriver work, ResolvedDriver game)
        {
            if (status.Device == null || (work != null && game != null &&
                DriverVersions.AreSame(work.Version, game.Version))) return DriverProfile.None;
            if (status.Next == DriverProfile.Work && work != null) return DriverProfile.Work;
            if (status.Next == DriverProfile.Game && game != null) return DriverProfile.Game;
            return DriverProfile.None;
        }
    }
}
