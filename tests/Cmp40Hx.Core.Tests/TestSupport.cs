using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Cmp40Hx.Core.Tests
{
    /// <summary>A throw-away folder under %TEMP%, deleted on Dispose.</summary>
    internal sealed class TempDir : IDisposable
    {
        public TempDir()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cmp40hx-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; private set; }

        public string Combine(params string[] parts)
        {
            string result = Path;
            foreach (string part in parts) result = System.IO.Path.Combine(result, part);
            return result;
        }

        /// <summary>Writes a UTF-8 text file (creating folders) and returns its full path.</summary>
        public string Write(string text, params string[] relativeParts)
        {
            string path = Combine(relativeParts);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            File.WriteAllText(path, text, new UTF8Encoding(false));
            return path;
        }

        public void Dispose()
        {
            try { Directory.Delete(Path, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>Builds small INF files shaped like the real NVIDIA display INF.</summary>
    internal static class SampleInf
    {
        public const string DefaultDriverVer = "DriverVer   = 10/19/2026, 32.0.16.2101";
        public const string DisplayClass = "Class       = Display";
        public const string Amd64Section = "NVIDIA_Devices.NTamd64.10.0";

        public const string Cmp40HxModelLine = "\"NVIDIA CMP 40HX\" = Section001, PCI\\VEN_10DE&DEV_1F0B";

        /// <summary>A valid display INF with the given model lines in an NTamd64 section.</summary>
        public static string Build(params string[] modelLines)
        {
            return BuildWith(DefaultDriverVer, DisplayClass, Amd64Section, modelLines);
        }

        public static string BuildWith(string driverVerLine, string classLine, string section, params string[] modelLines)
        {
            var lines = new List<string>
            {
                "; sample INF",
                "[Version]",
                "Signature   = \"$Windows NT$\"",
                classLine
            };
            if (driverVerLine != null) lines.Add(driverVerLine);
            lines.Add("");
            lines.Add("[" + section + "]");
            lines.AddRange(modelLines);
            lines.Add("");
            lines.Add("[Strings]");
            lines.Add("NVIDIA = \"NVIDIA\"");
            return string.Join("\r\n", lines);
        }
    }
}
