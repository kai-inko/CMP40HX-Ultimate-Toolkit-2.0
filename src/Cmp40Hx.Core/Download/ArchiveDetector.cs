using System.IO;

namespace Cmp40Hx.Core
{
    /// <summary>Port of Get-ArchiveKind: recognizes an archive by its first bytes, not by its extension.</summary>
    public static class ArchiveDetector
    {
        public static ArchiveKind Detect(string path)
        {
            var b = new byte[8];
            using (FileStream fs = File.OpenRead(path))
            {
                fs.Read(b, 0, b.Length);
            }

            if (b[0] == 0x50 && b[1] == 0x4B) return ArchiveKind.Zip;
            if (b[0] == 0x37 && b[1] == 0x7A && b[2] == 0xBC && b[3] == 0xAF) return ArchiveKind.SevenZip;
            if (b[0] == 0x52 && b[1] == 0x61 && b[2] == 0x72 && b[3] == 0x21) return ArchiveKind.Rar;
            // NVIDIA's self-extracting installer is a 7z SFX
            if (b[0] == 0x4D && b[1] == 0x5A) return ArchiveKind.Exe;
            return ArchiveKind.Unknown;
        }
    }
}
