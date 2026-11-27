using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Cmp40Hx.Core
{
    public interface ILog
    {
        void Write(string message);
    }

    public sealed class NullLog : ILog
    {
        public static readonly NullLog Instance = new NullLog();
        public void Write(string message) { }
    }

    /// <summary>
    /// Appends "yyyy-MM-dd HH:mm:ss  message" lines (same format as the PowerShell Write-AppLog).
    /// Logging must never break the program, so I/O failures are swallowed.
    /// </summary>
    public sealed class FileLog : ILog
    {
        private static readonly Encoding Utf8WithBom = new UTF8Encoding(true);
        private readonly object _gate = new object();

        public FileLog(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("path is empty.", "path");
            Path = path;
        }

        public string Path { get; private set; }

        public void Write(string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                          + "  " + message + Environment.NewLine;
            lock (_gate)
            {
                try
                {
                    string directory = System.IO.Path.GetDirectoryName(Path);
                    if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                    // StreamWriter only emits the BOM when the file is empty, so it appears once at the top.
                    File.AppendAllText(Path, line, Utf8WithBom);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
            }
        }
    }
}
