using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Cmp40Hx.Core
{
    /// <summary>
    /// Reads the new lines of a log file that another process is still writing. While the writer is running only
    /// complete lines (up to the last LF) are returned; the final read also returns a last line without LF.
    /// </summary>
    public sealed class LogFileTailer
    {
        private static readonly Regex LineBreak = new Regex(@"\r?\n", RegexOptions.CultureInvariant);
        private readonly string _path;
        private long _offset;

        public LogFileTailer(string path)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("path is empty.", "path");
            _path = path;
        }

        /// <summary>New non-blank lines since the last call. Never throws: an unreadable file just yields nothing.</summary>
        public IList<string> ReadNew(bool final)
        {
            var lines = new List<string>();
            if (!File.Exists(_path)) return lines;
            try
            {
                using (var fs = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    long length = fs.Length;
                    if (length <= _offset) return lines;

                    fs.Seek(_offset, SeekOrigin.Begin);
                    var buffer = new byte[length - _offset];
                    int read = fs.Read(buffer, 0, buffer.Length);
                    if (read <= 0) return lines;

                    int take = read;
                    if (!final)
                    {
                        int lastLf = Array.LastIndexOf(buffer, (byte)10, read - 1);
                        if (lastLf < 0) return lines;
                        take = lastLf + 1;
                    }

                    _offset += take;
                    string text = Encoding.UTF8.GetString(buffer, 0, take);
                    lines.AddRange(LineBreak.Split(text).Where(l => l.Trim().Length > 0));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return lines;
        }
    }

    /// <summary>Replaces the English phrases of the unlocker's log with a translation, in the order given.</summary>
    public sealed class LogTranslator
    {
        private readonly List<KeyValuePair<Regex, string>> _rules = new List<KeyValuePair<Regex, string>>();

        public LogTranslator(IEnumerable<KeyValuePair<string, string>> phrases)
        {
            if (phrases == null) throw new ArgumentNullException("phrases");
            foreach (KeyValuePair<string, string> pair in phrases)
            {
                var regex = new Regex(Regex.Escape(pair.Key), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                _rules.Add(new KeyValuePair<Regex, string>(regex, pair.Value));
            }
        }

        public string Translate(string line)
        {
            if (line == null) return null;
            string text = line;
            foreach (KeyValuePair<Regex, string> rule in _rules)
            {
                string replacement = rule.Value;
                text = rule.Key.Replace(text, m => replacement);
            }
            return text;
        }
    }

    /// <summary>
    /// Runs 40HXInstaller.exe or 40HXUninstaller.exe hidden with "-log file", and passes each new log line to
    /// <c>onLine</c> while it runs. Blocking: call it from a worker thread.
    /// </summary>
    public sealed class InstallerRunner
    {
        private readonly ILog _log;

        public InstallerRunner(ILog log)
        {
            _log = log ?? NullLog.Instance;
        }

        /// <param name="arguments">Already quoted where needed; the runner appends <c>-log "file"</c>.</param>
        /// <returns>The exit code of the program.</returns>
        /// <exception cref="FileNotFoundException">The exe is missing.</exception>
        /// <exception cref="OperationCanceledException">Cancelled; the program was killed.</exception>
        public int Run(string exePath, IEnumerable<string> arguments, string workingDirectory,
                       Action<string> onLine, CancellationToken cancel)
        {
            if (!File.Exists(exePath)) throw new FileNotFoundException("Unlocker program not found.", exePath);
            if (onLine == null) onLine = l => { };

            string logFile = Path.Combine(Path.GetTempPath(), "40HX_ui_" + Guid.NewGuid().ToString("N") + ".log");
            var args = new List<string>(arguments ?? new string[0]);
            args.Add("-log");
            args.Add("\"" + logFile + "\"");
            string commandLine = string.Join(" ", args);
            var tailer = new LogFileTailer(logFile);

            try
            {
                _log.Write("Installer: " + commandLine);
                var info = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = commandLine,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };

                using (Process process = Process.Start(info))
                {
                    while (!process.WaitForExit(150))
                    {
                        Pump(tailer, false, onLine);
                        if (!cancel.IsCancellationRequested) continue;

                        try { process.Kill(); }
                        catch (InvalidOperationException) { }
                        process.WaitForExit();
                        Pump(tailer, true, onLine);
                        throw new OperationCanceledException(cancel);
                    }
                    Pump(tailer, true, onLine);
                    return process.ExitCode;
                }
            }
            finally
            {
                try { File.Delete(logFile); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static void Pump(LogFileTailer tailer, bool final, Action<string> onLine)
        {
            foreach (string line in tailer.ReadNew(final)) onLine(line);
        }
    }
}
