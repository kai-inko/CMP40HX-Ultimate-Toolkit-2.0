using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cmp40Hx.Core;
using Cmp40Hx.Native;

namespace Cmp40Hx.App
{
    internal sealed class DiagnosticsTab : UserControl
    {
        private readonly Action<string> _writeLog;
        private readonly Action _openLog;
        private readonly Label _outputStatus;
        private readonly TextBox _checklist;
        private readonly TableLayoutPanel _actions;
        private readonly DarkProgressBar _progress;
        private const string PcieQuery = "--query-gpu=index,name,pci.bus_id,vbios_version,"
            + "pcie.link.gen.current,pcie.link.gen.max,pcie.link.width.current,pcie.link.width.max --format=csv";
        private const string BenchmarkProbe = @"import struct
import sys
from pathlib import Path

def check(label, query):
    try:
        result = query()
        print(('[OK] ' if result else '[--] ') + label + ': ' + str(result))
    except Exception as exc:
        print('[--] ' + label + ': ' + type(exc).__name__ + ': ' + str(exc))

print('Python: ' + sys.version.split()[0] + ' (' + str(struct.calcsize('P') * 8) + '-bit)')
print('Interpreter: ' + sys.executable)
check('Python 64-bit', lambda: struct.calcsize('P') == 8)

def check_numpy():
    import numpy
    return numpy.__version__

def check_cuda_python():
    from importlib.metadata import version
    from cuda.bindings import driver
    status, = driver.cuInit(0)
    if int(status) != 0:
        raise RuntimeError('cuInit: ' + str(status))
    status, supported = driver.cuDriverGetVersion()
    if int(status) != 0:
        raise RuntimeError('cuDriverGetVersion: ' + str(status))
    check('Driver CUDA API >= 13.5', lambda: supported >= 13050)
    print('Driver CUDA API: ' + str(supported))
    return version('cuda-python')

def check_torch():
    import torch
    check('PyTorch CUDA build', lambda: torch.version.cuda)
    check('PyTorch CUDA device', torch.cuda.is_available)
    check('PyTorch SM 7.5 kernels', lambda: 'sm_75' in torch.cuda.get_arch_list())
    def sm75():
        for index in range(torch.cuda.device_count()):
            props = torch.cuda.get_device_properties(index)
            print(f'CUDA GPU {index}: {props.name} (SM {props.major}.{props.minor})')
        return any('CMP 40HX' in torch.cuda.get_device_name(i).upper()
                   and torch.cuda.get_device_capability(i) == (7, 5)
                   for i in range(torch.cuda.device_count()))
    check('CMP 40HX SM 7.5 (INT8 / INT4)', sm75)
    return torch.__version__

def check_cupy():
    import cupy
    check('CuPy CUDA runtime', lambda: cupy.cuda.runtime.runtimeGetVersion())
    check('CuPy CUDA device count', lambda: cupy.cuda.runtime.getDeviceCount())
    check('CUDA NVRTC', lambda: cupy.cuda.nvrtc.getVersion())
    def toolkit_header():
        try:
            from cuda.pathfinder import find_nvidia_header_directory
            root = find_nvidia_header_directory('cudart')
        except ImportError:
            root = None
        if not root or not (Path(root) / 'mma.h').is_file():
            from cupy.cuda import get_cuda_path
            toolkit = get_cuda_path()
            root = str(Path(toolkit) / 'include') if toolkit else None
        if root and (Path(root) / 'mma.h').is_file():
            if not (Path(root) / 'crt' / 'mma.h').is_file():
                raise RuntimeError(f'crt/mma.h missing under {root}')
            return root
        return False
    check('CUDA WMMA headers (mma.h + crt/mma.h)', toolkit_header)
    return cupy.__version__

check('NumPy', check_numpy)
check('NVIDIA CUDA Python', check_cuda_python)
check('PyTorch', check_torch)
check('CuPy (INT8 / INT4)', check_cupy)
";

        public DiagnosticsTab(Action<string> writeLog, Action openLog)
        {
            _writeLog = writeLog;
            _openLog = openLog;
            BackColor = Theme.Background;
            Font = Theme.Base;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 8 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var actionRow = new RowStyle(SizeType.Absolute, 76);
            layout.RowStyles.Add(actionRow);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 8));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(layout);

            layout.Controls.Add(new Label { Text = Strings.BenchmarkGuideTitle, Font = Theme.Title, AutoSize = true }, 0, 0);
            var instructions = new Label { Text = Strings.BenchmarkGuide, AutoSize = true, UseMnemonic = false };
            void WrapGuide()
            {
                int width = layout.ClientSize.Width - layout.Padding.Horizontal - instructions.Margin.Horizontal;
                instructions.MaximumSize = new Size(Math.Max(1, width), 0);
            }
            layout.ClientSizeChanged += (s, e) => WrapGuide();
            WrapGuide();
            layout.Controls.Add(instructions, 0, 1);
            var readiness = Theme.Group(Strings.BenchmarkChecklistTitle);
            readiness.Dock = DockStyle.Fill;
            _checklist = Theme.LogBox();
            _checklist.Dock = DockStyle.Fill;
            _checklist.AccessibleName = Strings.BenchmarkChecklistTitle;
            _checklist.Text = Strings.BenchmarkCheckNotRun;
            readiness.Controls.Add(_checklist);
            layout.Controls.Add(readiness, 0, 2);
            layout.Controls.Add(new Label { Text = Strings.ButtonsNote, ForeColor = Theme.Muted, AutoSize = true }, 0, 3);
            _actions = new TableLayoutPanel
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
                ColumnCount = 3, RowCount = 4, Margin = new Padding(0)
            };
            for (int i = 0; i < 3; i++)
                _actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            for (int i = 0; i < 4; i++)
                _actions.RowStyles.Add(new RowStyle(SizeType.Percent, i < 2 ? 1 : 0));
            layout.Controls.Add(_actions, 0, 4);
            void FitActions()
            {
                int available = layout.ClientSize.Width - layout.Padding.Horizontal;
                _actions.Width = Math.Min(1008 * DeviceDpi / 96, Math.Max(0, available));
            }
            layout.ClientSizeChanged += (s, e) => FitActions();
            FitActions();

            AddAction(Strings.AuditButton, Theme.Navy, 0, 0, async () =>
                await RunAsync(Strings.AuditRunning, BuildAudit));
            AddAction(Strings.BenchmarkCheckButton, Theme.Navy, 1, 0, OnBenchmarkCheck);
            AddAction(Strings.BenchmarkButton, Theme.Blue, 2, 0, OnBenchmark);
            var advanced = Theme.FlatButton(Strings.ShowAdvancedActions, Theme.Navy);
            advanced.Dock = DockStyle.Fill;
            _actions.Controls.Add(advanced, 0, 1);
            var extraActions = new[]
            {
                AddAction(Strings.PcieButton, Theme.Navy, 0, 2, async () =>
                    await RunAsync(Strings.AuditRunning, () => ReadNvidia(PcieQuery))),
                AddAction(Strings.NvidiaButton, Theme.Navy, 1, 2, async () =>
                    await RunAsync(Strings.AuditRunning, () => ReadNvidia("-q"))),
                AddAction(Strings.SelfTestButton, Theme.Navy, 2, 2, async () =>
                    await RunAsync(Strings.AuditRunning, BuildSelfTest)),
                AddAction(Strings.SavedReportButton, Theme.Navy, 0, 3, ReadSavedReport),
                AddAction(Strings.ClpeakButton, Theme.Navy, 1, 3, OnClpeak)
            };
            bool expanded = false;
            void SetAdvancedVisibility()
            {
                layout.SuspendLayout();
                _actions.SuspendLayout();
                foreach (Button button in extraActions) button.Visible = expanded;
                _actions.RowStyles[2].Height = _actions.RowStyles[3].Height = expanded ? 1 : 0;
                actionRow.Height = (expanded ? 152 : 76) * DeviceDpi / 96;
                advanced.Text = expanded ? Strings.HideAdvancedActions : Strings.ShowAdvancedActions;
                _actions.ResumeLayout();
                layout.ResumeLayout();
            }
            advanced.Click += (s, e) =>
            {
                expanded = !expanded;
                SetAdvancedVisibility();
            };
            SetAdvancedVisibility();

            _progress = new DarkProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, Visible = false, Margin = new Padding(0) };
            layout.Controls.Add(_progress, 0, 5);
            var logLink = new LinkLabel { Text = Strings.OpenDiagnosticsLog, AutoSize = true };
            logLink.LinkClicked += (s, e) => _openLog();
            layout.Controls.Add(logLink, 0, 6);
            _outputStatus = new Label { ForeColor = Theme.Muted, AutoSize = true };
            layout.Controls.Add(_outputStatus, 0, 7);

        }

        private Button AddAction(string text, Color color, int column, int row, Action run)
        {
            Button button = Theme.FlatButton(text, color);
            button.Dock = DockStyle.Fill;
            button.Click += (sender, args) => run();
            _actions.Controls.Add(button, column, row);
            return button;
        }

        private async Task RunAsync(string pending, Func<string> work, string error = Strings.ReadError, TextBox output = null)
        {
            var host = FindForm() as MainForm;
            if (!_actions.Enabled || (host != null && !host.TryBeginTask(this))) return;
            _actions.Enabled = false;
            _progress.Visible = true;
            ShowOutput(output, pending);
            _outputStatus.Text = output == null ? pending : "";
            try
            {
                string result = await Task.Run(work);
                if (!IsDisposed)
                {
                    ShowOutput(output, result);
                    if (output == _checklist) output.Select(0, 0);
                    if (output == null) _outputStatus.Text = Strings.DiagnosticsOutputReady;
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    ShowOutput(output, error + ex.Message);
                    if (output == null) _outputStatus.Text = error.TrimEnd(' ', ':');
                }
            }
            finally
            {
                host?.EndTask(this);
                if (!IsDisposed)
                {
                    _progress.Visible = false;
                    _actions.Enabled = true;
                }
            }
        }

        private void ShowOutput(TextBox output, string text)
        {
            if (output == null)
                _writeLog(text);
            else
                output.Text = text;
        }

        private static string BuildAudit()
        {
            var report = new StringBuilder();
            AppendSection(report, Strings.AuditWindows, () => StatusReport.Build(Program.Paths));
            AppendSection(report, Strings.AuditNvidia, () => ReadNvidia("-q"));
            AppendSection(report, Strings.AuditSaved, BuildSavedReport);
            return report.ToString();
        }

        private static void AppendSection(StringBuilder report, string title, Func<string> read)
        {
            report.AppendLine("== " + title + " ==");
            try { report.AppendLine(read()); }
            catch (Exception ex) { report.AppendLine(Strings.ReadError + ex.Message); }
            report.AppendLine();
        }

        private static string ReadNvidia(string arguments)
        {
            // The app is elevated: never resolve an executable from PATH, --home, or the current directory.
            string executable = Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe");
            if (!File.Exists(executable))
                executable = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    @"NVIDIA Corporation\NVSMI\nvidia-smi.exe");
            if (!Path.IsPathRooted(executable) || !File.Exists(executable)) return Strings.NvidiaMissing;

            return Strings.NvidiaScope + Environment.NewLine + Environment.NewLine
                + ReadTool(executable, arguments, Path.GetDirectoryName(executable), 15);
        }

        private async void OnBenchmark()
        {
            string directory = BenchmarkSetup.Folder;
            string script = Path.Combine(directory, "compute.py");
            if (!File.Exists(script))
            {
                _writeLog(Strings.BenchmarkMissing + script);
                _outputStatus.Text = Strings.BenchmarkMissing.TrimEnd(' ', ':');
                return;
            }

            string python = SelectTrustedPython(Strings.BenchmarkPython, Strings.BenchmarkButton, Strings.BenchmarkConfirm);
            if (python == null) return;

            await RunAsync(Strings.BenchmarkRunning, () => RunBenchmarkScript(python, script, false),
                Strings.BenchmarkError);
        }

        private async void OnClpeak()
        {
            string executable = BenchmarkSetup.ClpeakExecutable;
            if (!BenchmarkSetup.HasClpeak)
            {
                _writeLog(Strings.ClpeakMissing);
                _outputStatus.Text = Strings.ClpeakMissing;
                return;
            }

            if (MessageBox.Show(this, Strings.ClpeakConfirm + "\r\n\r\n" + executable, Strings.ClpeakButton,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            await RunAsync(Strings.ClpeakRunning, () =>
            {
                string directory = Path.GetDirectoryName(executable);
                string inventory = ReadTool(executable, "--cuda --list-devices", directory, 30, true);
                // Match the CUDA device selector used by Run-FullBenchmark.ps1.
                var devices = Regex.Matches(inventory, @"^[ \t]*(cuda:[0-9]+)[ \t]+[^\r\n]*\bCMP[ \t]*40HX\b",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                    .Cast<Match>().Select(match => match.Groups[1].Value.ToLowerInvariant()).Distinct().ToArray();
                if (devices.Length == 0) return Strings.ClpeakNoDevice + "\r\n\r\n" + inventory;
                string deviceList = string.Join(",", devices);
                return "clpeak CUDA: " + deviceList + "\r\n\r\n"
                    + ReadTool(executable, "--cuda --devices " + deviceList + " --bandwidth --compute", directory, 900);
            }, Strings.BenchmarkError);
        }

        private async void OnBenchmarkCheck()
        {
            string directory = BenchmarkSetup.Folder;
            var report = new StringBuilder(Strings.BenchmarkCheckScope).AppendLine();
            foreach (string name in new[] { "compute.py", "integer_compute.py" })
            {
                bool present = File.Exists(Path.Combine(directory, name));
                report.AppendLine((present ? "[OK] " : "[--] ") + name + ": " +
                    (present ? Strings.BenchmarkCheckPresent : Strings.BenchmarkCheckMissing));
            }
            _checklist.Text = report.ToString() + Strings.BenchmarkCheckNotRun;
            string python = SelectTrustedPython(Strings.BenchmarkCheckPython, Strings.BenchmarkCheckButton, Strings.BenchmarkCheckConfirm);
            if (python == null) return;

            await RunAsync(Strings.BenchmarkCheckRunning, () =>
            {
                report.AppendLine();
                string script = Path.Combine(directory, "compute.py");
                if (File.Exists(script))
                    report.AppendLine(RunBenchmarkScript(python, script, true));
                report.Append(ReadTool(python, "-I -u -X utf8 -c \"" + BenchmarkProbe + "\"",
                    Directory.Exists(directory) ? directory : Path.GetDirectoryName(python), 45));
                return report.ToString();
            }, output: _checklist);
        }

        private static string RunBenchmarkScript(string python, string script, bool checkOnly)
        {
            // Old portable copies ignore --check-integer and would run a full benchmark.
            if (!File.ReadAllText(script).Contains("BENCHMARK_PROTOCOL = 2"))
                return Strings.BenchmarkScriptOld;
            return ReadTool(python, "-I -u -X utf8 \"" + script + "\"" + (checkOnly ? " --check-integer" : ""),
                Path.GetDirectoryName(script), checkOnly ? 120 : 240);
        }

        private string SelectTrustedPython(string pickerTitle, string actionTitle, string confirmation)
        {
            string python;
            using (var picker = new OpenFileDialog
            {
                Title = pickerTitle,
                Filter = "Python (python.exe)|python.exe",
                FileName = File.Exists(BenchmarkSetup.Python) ? BenchmarkSetup.Python : "",
                RestoreDirectory = true
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return null;
                python = picker.FileName;
            }
            if (!Path.IsPathRooted(python) || !File.Exists(python)
                || !string.Equals(Path.GetFileName(python), "python.exe", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, pickerTitle, actionTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            return MessageBox.Show(this, confirmation + python, actionTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes
                ? python : null;
        }

        internal static string ReadTool(string executable, string arguments, string directory, int timeoutSeconds, bool requireSuccess = false)
        {
            var info = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            if (requireSuccess) info.EnvironmentVariables["PIP_CONFIG_FILE"] = "nul";
            using (Process process = Process.Start(info))
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> error = process.StandardError.ReadToEndAsync();
                bool exited = process.WaitForExit(timeoutSeconds * 1000);
                if (!exited)
                {
                    try { process.Kill(); }
                    catch (InvalidOperationException) { }
                }
                var report = new StringBuilder();
                if (!exited) report.AppendLine(string.Format(Strings.ToolTimeout, timeoutSeconds));
                else if (process.ExitCode != 0) report.AppendLine(string.Format(Strings.ToolExitCode, process.ExitCode));

                if (Task.WaitAll(new Task[] { output, error }, 3000))
                {
                    if (!string.IsNullOrWhiteSpace(output.Result)) report.AppendLine(output.Result.TrimEnd());
                    if (!string.IsNullOrWhiteSpace(error.Result)) report.AppendLine(error.Result.TrimEnd());
                }
                else report.AppendLine(Strings.ToolOutputError);
                if (requireSuccess && (!exited || process.ExitCode != 0))
                    throw new InvalidOperationException(report.ToString());
                return report.Length == 0 ? Strings.ToolNoOutput : report.ToString();
            }
        }

        private static string BuildSelfTest()
        {
            var report = new StringBuilder();
            report.AppendLine(Strings.SelfTestOs + Environment.OSVersion.VersionString);
            report.AppendLine(Strings.SelfTestProcess + (Environment.Is64BitProcess ? "64-bit" : "32-bit"));
            report.AppendLine(Strings.SelfTestRuntime + Environment.Version);
            report.AppendLine();
            bool allOk = true;
            foreach (StructSizeCheck check in NativeSelfTest.CheckStructLayouts())
            {
                allOk &= check.Ok;
                report.AppendLine(string.Format(Strings.SelfTestFormat, check.Name, check.Actual, check.Expected,
                    check.Ok ? "OK" : Strings.SelfTestMismatch));
            }
            report.AppendLine();
            report.AppendLine(allOk ? Strings.SelfTestPass : Strings.SelfTestFail);
            return report.ToString();
        }

        internal async void ReadSavedReport()
        {
            if (!_actions.Enabled)
            {
                MessageBox.Show(this, Strings.DiagnosticsBusy, Strings.TabDiagnostics,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _openLog();
            await RunAsync(Strings.ReadingSavedReport, BuildSavedReport);
        }

        private static string BuildSavedReport()
        {
            string path = UnlockerLocations.DiagnoseFile(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            try
            {
                string report = File.ReadAllText(path);
                return Strings.SavedReportNote + Environment.NewLine + path + Environment.NewLine
                    + Environment.NewLine + (string.IsNullOrWhiteSpace(report) ? Strings.SavedReportEmpty : report);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                bool missing = ex is FileNotFoundException || ex is DirectoryNotFoundException;
                return (missing ? Strings.SavedReportMissing : Strings.ReadError + ex.Message) + Environment.NewLine + path;
            }
        }
    }
}
