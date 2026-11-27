using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace Cmp40Hx.App
{
    internal static class BenchmarkSetup
    {
        internal static readonly string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Benchmarks");
        private static readonly string EnvironmentFolder = Path.Combine(Folder, ".venv-cu13");
        internal static readonly string Python = Path.Combine(EnvironmentFolder, "Scripts", "python.exe");
        private static readonly string Runtime = Path.Combine(Folder, ".python");
        private static readonly string Clpeak = Path.Combine(Folder, "clpeak");
        internal static readonly string ClpeakExecutable = Path.Combine(Clpeak, "clpeak.exe");
        internal static readonly string[] ScriptNames = { "compute.py", "integer_compute.py" };
        private const string Pip = "-I -X utf8 -m pip --isolated --require-virtualenv --disable-pip-version-check --no-input --no-cache-dir ";

        internal static bool HasRuntime => File.Exists(Path.Combine(Runtime, "python.exe"));
        internal static bool HasClpeak => File.Exists(ClpeakExecutable);
        internal static bool HasTorch => HasPackages("torch");
        internal static bool HasCuda => HasPackages("cupy_cuda13x", "numpy", "cuda_python", "cuda_toolkit", "nvidia_cuda_crt");

        private static bool HasPackages(params string[] names)
        {
            string site = Path.Combine(EnvironmentFolder, "Lib", "site-packages");
            return File.Exists(Python) && Directory.Exists(site)
                && names.All(name => Directory.GetDirectories(site, name + "-*.dist-info").Length != 0);
        }

        internal static string InstallRuntime()
        {
            const string feed = "https://api.nuget.org/v3-flatcontainer/python/";
            using (var client = new WebClient())
            {
                var index = new JavaScriptSerializer().Deserialize<Dictionary<string, string[]>>(client.DownloadString(feed + "index.json"));
                var version = index["versions"].Select(text => Version.TryParse(text, out Version parsed) ? parsed : null)
                    .Where(v => v != null && v.Major == 3 && v.Minor == 14 && v.Build >= 0 && v.Revision < 0)
                    .OrderByDescending(v => v).FirstOrDefault();
                if (version == null) throw new InvalidDataException(feed);
                InstallArchive(client, feed + version + "/python." + version + ".nupkg", Runtime, "python.exe", "tools");
                return "CPython " + version;
            }
        }

        internal static string InstallClpeak()
        {
            // Pin the Windows CUDA release and verify its published SHA-256 before extracting.
            using (var client = new WebClient())
                InstallArchive(client, "https://github.com/krrishnarraj/clpeak/releases/download/3.0.5/clpeak-3.0.5-windows-AMD64-cuda.zip",
                    Clpeak, "clpeak.exe", null, "95e044087b3d884629bd074f0c750a76027ea4cd08ea7a3c7699e3d7bb67def4");
            return "clpeak 3.0.5 (CUDA x64)";
        }

        private static void InstallArchive(WebClient client, string url, string target, string executable, string subfolder, string hash = null)
        {
            EnsureFolder();
            string stage = Path.Combine(Folder, ".install-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            try
            {
                string archivePath = Path.Combine(stage, "download.zip");
                client.DownloadFile(url, archivePath);
                if (hash != null)
                    using (var sha = SHA256.Create())
                    using (var file = File.OpenRead(archivePath))
                        if (!string.Equals(hash, BitConverter.ToString(sha.ComputeHash(file)).Replace("-", ""),
                            StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(url + " (SHA-256)");
                string unpack = Path.Combine(stage, "unpack");
                using (var archive = ZipFile.OpenRead(archivePath))
                    foreach (var entry in archive.Entries)
                    {
                        string path = Path.GetFullPath(Path.Combine(unpack, entry.FullName));
                        if (entry.FullName.Contains(":") || !path.StartsWith(unpack + Path.DirectorySeparatorChar,
                            StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(entry.FullName);
                        if (entry.Name.Length == 0) Directory.CreateDirectory(path);
                        else
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(path));
                            entry.ExtractToFile(path);
                        }
                    }
                string source = subfolder != null ? Path.Combine(unpack, subfolder) : Path.GetDirectoryName(
                    Directory.GetFiles(unpack, executable, SearchOption.AllDirectories).Single());
                if (!File.Exists(Path.Combine(source, executable))) throw new FileNotFoundException(executable);
                string backup = Path.Combine(stage, "previous");
                RejectLink(target);
                if (Directory.Exists(target)) Directory.Move(target, backup);
                try { Directory.Move(source, target); }
                catch
                {
                    if (Directory.Exists(backup)) Directory.Move(backup, target);
                    throw;
                }
            }
            finally
            {
                // Keep an unrecovered previous install if rollback itself failed.
                if (Directory.Exists(target) || !Directory.Exists(Path.Combine(stage, "previous"))) DeleteTree(stage);
            }
        }

        internal static string InstallPackages(bool torch, bool cuda)
        {
            const string validate = "-I -X utf8 -c \"import sys,sysconfig; "
                + "sys.exit(0 if sys.implementation.name == 'cpython' and (3,11) <= sys.version_info[:2] <= (3,14) "
                + "and sysconfig.get_platform() == 'win-amd64' else 'Requires CPython 3.11-3.14 for Windows x64')\"";
            EnsureFolder();
            RejectLink(EnvironmentFolder);
            RejectLink(Path.GetDirectoryName(Python));
            RejectLink(Python);
            string output = "";
            if (!File.Exists(Python))
            {
                if (!HasRuntime) output += InstallRuntime() + Environment.NewLine;
                string basePython = Path.Combine(Runtime, "python.exe");
                RejectLink(Runtime);
                RejectLink(basePython);
                DiagnosticsTab.ReadTool(basePython, validate, Runtime, 30, true);
                DiagnosticsTab.ReadTool(basePython, "-I -X utf8 -m venv \"" + EnvironmentFolder + "\"", Folder, 180, true);
            }
            DiagnosticsTab.ReadTool(Python, validate, Folder, 30, true);
            const string install = Pip + "install --upgrade --only-binary=:all: --timeout 45 --retries 2 --index-url ";
            // R620 (including 621.01) supports CTK 13.5. Bound the toolkit minor:
            // a future CTK can require a newer driver/PTX JIT even within CUDA 13.
            // PyTorch's independently packaged CUDA 13.0 wheels remain compatible.
            if (torch) output += DiagnosticsTab.ReadTool(Python, install + "https://download.pytorch.org/whl/cu130 torch", Folder, 1800, true);
            if (cuda) output += DiagnosticsTab.ReadTool(Python, install + "https://pypi.org/simple \"cupy-cuda13x[ctk]\" numpy "
                    + "\"cuda-python>=13.5,<13.6\" \"cuda-toolkit[crt]==13.5.*\"", Folder, 1800, true);
            return output + DiagnosticsTab.ReadTool(Python, Pip + "check", Folder, 60, true);
        }

        internal static void EnsureFolder()
        {
            RejectLink(Folder);
            Directory.CreateDirectory(Folder);
        }

        internal static void RemovePython(bool scripts)
        {
            EnsureFolder();
            if (scripts)
                foreach (string name in ScriptNames) File.Delete(Path.Combine(Folder, name));
            else
            {
                DeleteTree(EnvironmentFolder);
                DeleteTree(Runtime);
            }
        }

        private static void RejectLink(string path)
        {
            if ((Directory.Exists(path) || File.Exists(path)) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException(path + " (reparse point)");
        }

        private static void DeleteTree(string path)
        {
            RejectLink(path);
            if (!Directory.Exists(path)) return;
            foreach (string child in Directory.GetDirectories(path)) DeleteTree(child);
            Directory.Delete(path, true);
        }
    }
}
