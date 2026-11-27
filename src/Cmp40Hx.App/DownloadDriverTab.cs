using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cmp40Hx.Core;
using Microsoft.VisualBasic.FileIO;

namespace Cmp40Hx.App
{
    /// <summary>Tab "Tải driver": shows what is on disk and runs the DriverPreparer workflows.</summary>
    internal sealed class DownloadDriverTab : UserControl
    {
        private readonly Label _lblDart;
        private readonly Label _lblFix;
        private readonly Label _lblUnlocker;
        private readonly CheckBox _chkNvenc;
        private readonly CheckBox _chkRainCandy;
        private readonly Button _btnPrepare;
        private readonly Button _btnUnlocker;
        private readonly Button _btnUpdate;
        private readonly Button _btnCancel;
        private readonly Button _btnPreviousPackage;
        private readonly Button _btnDeleteFolder;
        private readonly Button[] _componentButtons;
        private readonly DarkProgressBar _progress;
        private readonly Label _percent;
        private readonly Label _status;
        private readonly Action<string> _writeLog;

        private CancellationTokenSource _cts;

        /// <summary>Raised after each run (and its status refresh). The main form does not use it yet.</summary>
        public event EventHandler StatusChanged;

        public DownloadDriverTab(Action<string> writeLog)
        {
            _writeLog = writeLog;
            BackColor = Theme.Background;
            Font = Theme.Base;
            Size = new Size(720, 700);

            Controls.Add(new Label
            {
                Text = StringsDownload.Title,
                Font = Theme.Title,
                ForeColor = Theme.Navy,
                Location = new Point(24, 14),
                Size = new Size(660, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });
            Controls.Add(new Label
            {
                Text = StringsDownload.Info,
                ForeColor = Theme.Muted,
                Location = new Point(24, 44),
                Size = new Size(660, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            GroupBox group = Theme.Group(StringsDownload.GroupStatus);
            group.Location = new Point(12, 86);
            group.Size = new Size(696, 148);
            group.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(group);

            _lblDart = StatusLabel(StringsDownload.DartUnchecked, 24);
            _lblFix = StatusLabel(StringsDownload.FixUnchecked, 48);
            _lblUnlocker = StatusLabel(StringsDownload.UnlockerUnchecked, 72);
            group.Controls.Add(_lblDart);
            group.Controls.Add(_lblFix);
            group.Controls.Add(_lblUnlocker);

            group.Controls.Add(new Label
            {
                Text = StringsDownload.DriveVersion,
                ForeColor = Theme.Navy,
                Location = new Point(14, 96),
                AutoSize = true
            });
            var driveVersion = new ComboBox
            {
                AccessibleName = StringsDownload.DriveVersion,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(134, 92),
                Width = 110
            };
            for (int i = 0; i < DriverDriveCatalog.Releases.GetLength(0); i++)
                driveVersion.Items.Add(DriverDriveCatalog.Releases[i, 0]);
            driveVersion.SelectedIndex = 0;
            group.Controls.Add(driveVersion);

            var openDrive = new LinkLabel
            {
                Text = StringsDownload.OpenDriveRelease,
                Location = new Point(256, 96),
                AutoSize = true
            };
            openDrive.LinkClicked += (s, e) =>
            {
                string folderId = DriverDriveCatalog.Releases[driveVersion.SelectedIndex, 1];
                try
                {
                    using (Process.Start(new ProcessStartInfo("https://drive.google.com/drive/folders/" + folderId)
                    {
                        UseShellExecute = true
                    })) { }
                }
                catch (Win32Exception ex)
                {
                    ShowError(StringsDownload.OpenDriveError, ex.Message);
                }
            };
            group.Controls.Add(openDrive);

            var openFolder = Theme.FlatButton(StringsDownload.OpenDriverFolder, Theme.Navy);
            openFolder.Location = new Point(522, 92);
            openFolder.Size = new Size(160, 26);
            openFolder.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            openFolder.Click += (s, e) =>
            {
                string folder = Program.Paths.DownloadsDirectory;
                if (!Directory.Exists(folder))
                {
                    MessageBox.Show(this, StringsDownload.DriverFolderNotFound, StringsDownload.TabTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                try
                {
                    using (Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true, Verb = "open" })) { }
                }
                catch (Win32Exception ex)
                {
                    ShowError(StringsDownload.OpenDriverFolderError, ex.Message);
                }
            };
            group.Controls.Add(openFolder);

            _chkNvenc = new CheckBox
            {
                Text = StringsDownload.PreferNvenc,
                Checked = true,
                Location = new Point(14, 119),
                Size = new Size(380, 24),
                ForeColor = Theme.Navy
            };
            group.Controls.Add(_chkNvenc);

            _chkRainCandy = new CheckBox
            {
                Text = StringsDownload.RainCandyMode,
                Location = new Point(394, 119),
                AutoSize = true,
                ForeColor = Theme.Navy
            };
            group.Controls.Add(_chkRainCandy);

            var actions = new TableLayoutPanel
            {
                Location = new Point(8, 238),
                Size = new Size(704, 300),
                ColumnCount = 4,
                RowCount = 11,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize
            };
            for (int column = 0; column < 4; column++)
                actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            for (int row = 0; row < actions.RowCount; row++)
                actions.RowStyles.Add(new RowStyle(SizeType.Absolute,
                    row == 0 || row == 2 || row == 9 ? 18F : row == 5 ? 22F : 32F));
            Controls.Add(actions);

            void AddHeading(string text, int row)
            {
                var label = new Label
                {
                    Text = text,
                    ForeColor = Theme.Muted,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.BottomLeft,
                    Margin = new Padding(4, 0, 4, 0)
                };
                actions.Controls.Add(label, 0, row);
                actions.SetColumnSpan(label, 4);
            }

            AddHeading(StringsDownload.SectionDriver, 0);
            AddHeading(StringsDownload.SectionBenchmark, 2);
            AddHeading(StringsDownload.SectionMaintenance, 9);

            _btnPrepare = AddAction(actions, Theme.FlatButton(StringsDownload.ButtonPrepare, Theme.Blue), 0, 1, 2);
            _btnUpdate = AddAction(actions, Theme.FlatButton(StringsDownload.ButtonUpdate, Theme.Navy), 2, 1, 2);
            _btnUnlocker = AddAction(actions, Theme.FlatButton(StringsDownload.ButtonUnlocker, Theme.Navy), 3, 6);
            _btnPreviousPackage = AddAction(actions, Theme.FlatButton(StringsDownload.ButtonPreviousPackage, Theme.Navy), 2, 7, 2);
            _btnDeleteFolder = AddAction(actions, Theme.FlatButton(StringsDownload.ButtonDeleteFolder, Theme.Orange), 1, 10);
            _btnCancel = AddAction(actions, Theme.FlatButton(StringsDownload.ButtonCancel, Theme.Navy), 3, 4);
            _btnCancel.Enabled = false;

            var advancedToggle = AddAction(actions, Theme.FlatButton(StringsDownload.ShowAdvanced, Theme.Navy), 2, 3, 2);
            Button benchmarkInstall = Theme.FlatButton(StringsDownload.ButtonBenchmarkInstall, Theme.Navy);
            benchmarkInstall.Click += async (s, e) => await InstallBenchmarkAsync(true, true, true, true);
            Button removeEnv = Theme.FlatButton(StringsDownload.RemoveBenchmarkEnv, Theme.Orange);
            removeEnv.Click += async (s, e) => await RemoveBenchmarkAsync(false);
            Button removeScripts = Theme.FlatButton(StringsDownload.RemoveBenchmarkScripts, Theme.Orange);
            removeScripts.Click += async (s, e) => await RemoveBenchmarkAsync(true);
            var applyPatch = Theme.FlatButton(StringsDownload.ButtonApplyPatch, Theme.Navy);
            applyPatch.Click += async (s, e) => await ApplyExtractedPatchAsync();

            _componentButtons = new[]
            {
                ComponentButton(actions, StringsDownload.ButtonNvidiaOnly, 0, 6,
                    async () => { bool nvenc = _chkNvenc.Checked; await RunAsync((p, ct) => p.DownloadNvidiaOnly(nvenc, ct)); }),
                ComponentButton(actions, StringsDownload.ButtonPatchOnly, 1, 6,
                    async () => { bool nvenc = _chkNvenc.Checked; await RunAsync((p, ct) => p.DownloadDartraidenPatchOnly(nvenc, ct)); }),
                ComponentButton(actions, StringsDownload.ButtonFixOnly, 2, 6, async () => await RunAsync((p, ct) => p.DownloadFixOnly(ct))),
                AddAction(actions, applyPatch, 0, 7, 2),
                ComponentButton(actions, StringsDownload.ButtonPython, 0, 8, async () => await InstallBenchmarkAsync(true, false, false, false)),
                ComponentButton(actions, StringsDownload.ButtonPyTorch, 1, 8, async () => await InstallBenchmarkAsync(false, true, false, false)),
                ComponentButton(actions, StringsDownload.ButtonCuda, 2, 8, async () => await InstallBenchmarkAsync(false, false, true, false)),
                ComponentButton(actions, StringsDownload.ButtonClpeak, 3, 8, async () => await InstallBenchmarkAsync(false, false, false, true)),
                AddAction(actions, benchmarkInstall, 0, 3, 2),
                ComponentButton(actions, StringsDownload.ButtonBenchmarkFiles, 0, 10, RestoreBenchmarkFiles),
                AddAction(actions, removeEnv, 2, 10),
                AddAction(actions, removeScripts, 3, 10)
            };

            bool showAdvanced = false;
            void SetAdvancedVisibility()
            {
                actions.SuspendLayout();
                try
                {
                    foreach (Control control in actions.Controls)
                        if (actions.GetRow(control) >= 6)
                            control.Visible = showAdvanced;
                    advancedToggle.Text = showAdvanced ? StringsDownload.HideAdvanced : StringsDownload.ShowAdvanced;
                }
                finally { actions.ResumeLayout(); }
            }
            advancedToggle.Click += (s, e) =>
            {
                showAdvanced = !showAdvanced;
                SetAdvancedVisibility();
            };
            SetAdvancedVisibility();

            var progressRow = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4, 2, 4, 2), Size = new Size(520, 28) };
            _progress = new DarkProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Location = new Point(0, 7),
                Size = new Size(470, 14),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _percent = new Label
            {
                Text = "0%",
                TextAlign = ContentAlignment.MiddleRight,
                Dock = DockStyle.Right,
                Width = 50
            };
            _status = new Label
            {
                Text = "● " + DrvMessages.Format(DrvMsg.StatusReady),
                ForeColor = Theme.Muted,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 0, 4, 0)
            };
            progressRow.Controls.Add(_progress);
            progressRow.Controls.Add(_percent);
            actions.Controls.Add(progressRow, 0, 4);
            actions.SetColumnSpan(progressRow, 3);
            actions.Controls.Add(_status, 0, 5);
            actions.SetColumnSpan(_status, 4);

            void FitActions()
            {
                int maxWidth = 1008 * DeviceDpi / 96; // Includes the two 4 px outer button margins.
                actions.Width = Math.Min(maxWidth, Math.Max(0, ClientSize.Width - 2 * actions.Left));
            }
            FitActions();
            ClientSizeChanged += (s, e) => FitActions();

            _chkRainCandy.CheckedChanged += (s, e) =>
                _btnPrepare.Text = _chkRainCandy.Checked ? StringsDownload.ButtonRainCandy : StringsDownload.ButtonPrepare;
            _btnPrepare.Click += async (s, e) =>
            {
                if (_chkRainCandy.Checked)
                {
                    await RunAsync((p, ct) => p.DownloadRainCandy(ct));
                    return;
                }
                bool nvenc = _chkNvenc.Checked;
                await RunAsync((p, ct) => p.PrepareMissing(nvenc, ct), canCancel: false);
            };
            _btnUpdate.Click += async (s, e) =>
            {
                bool nvenc = _chkNvenc.Checked;
                await RunAsync((p, ct) => p.UpdateIfNewer(nvenc, ct), canCancel: false);
            };
            _btnUnlocker.Click += async (s, e) => await RunAsync((p, ct) => p.UnlockerOnly(ct), canCancel: false);
            _btnPreviousPackage.Click += async (s, e) => await RunLocalAsync(SelectPreviousPackageAsync);
            _btnDeleteFolder.Click += async (s, e) => await RunLocalAsync(DeleteFolderAsync);
            _btnCancel.Click += (s, e) =>
            {
                CancellationTokenSource cts = _cts;
                if (cts != null) cts.Cancel();
            };

            Load += async (s, e) =>
            {
                AppendLog(DrvMessages.Format(DrvMsg.TabReady));
                await RefreshStatusAsync();
            };
        }

        private static Button AddAction(TableLayoutPanel grid, Button button, int column, int row, int span = 1)
        {
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(4, 2, 4, 2);
            button.TabIndex = row * grid.ColumnCount + column;
            grid.Controls.Add(button, column, row);
            if (span > 1) grid.SetColumnSpan(button, span);
            return button;
        }

        private static Button ComponentButton(TableLayoutPanel grid, string caption, int column, int row, Action click, int span = 1)
        {
            Button button = Theme.FlatButton(caption, Theme.Navy);
            button.Click += (s, e) => click();
            return AddAction(grid, button, column, row, span);
        }

        private void RestoreBenchmarkFiles()
        {
            try { EnsureBenchmarkFiles(); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowError(DrvMessages.Format(DrvMsg.Error, ex.Message), ex.ToString());
            }
        }

        private void EnsureBenchmarkFiles()
        {
            string folder = BenchmarkSetup.Folder;
            BenchmarkSetup.EnsureFolder();
            foreach (string name in BenchmarkSetup.ScriptNames)
            {
                string path = Path.Combine(folder, name);
                if (File.Exists(path)) continue;
                using (var source = typeof(DownloadDriverTab).Assembly.GetManifestResourceStream("Cmp40Hx.App.Benchmarks." + name))
                {
                    if (source == null) throw new FileNotFoundException(name);
                    using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                        source.CopyTo(file);
                }
            }
            AppendLog(StringsDownload.BenchmarkFilesReady + folder);
        }

        private bool ShouldInstall(bool requested, bool exists, string name)
        {
            if (!requested || !exists) return requested;
            var answer = MessageBox.Show(this, string.Format(StringsDownload.BenchmarkReuse, name),
                name, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel) throw new OperationCanceledException();
            return answer == DialogResult.No;
        }

        private async Task InstallBenchmarkAsync(bool python, bool torch, bool cuda, bool clpeak)
        {
            if (MessageBox.Show(this, StringsDownload.BenchmarkInstallConfirm + "\r\n\r\n" + BenchmarkSetup.Folder,
                StringsDownload.ButtonBenchmarkInstall, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            await RunLocalAsync(async () =>
            {
                BenchmarkSetup.EnsureFolder();
                bool installPython = ShouldInstall(python, BenchmarkSetup.HasRuntime, "Python");
                bool installTorch = ShouldInstall(torch, BenchmarkSetup.HasTorch, "PyTorch");
                bool installCuda = ShouldInstall(cuda, BenchmarkSetup.HasCuda, "CUDA / CuPy");
                bool installClpeak = ShouldInstall(clpeak, BenchmarkSetup.HasClpeak, "clpeak");
                if (torch || cuda) EnsureBenchmarkFiles();
                _progress.Style = ProgressBarStyle.Marquee;
                _status.Text = StringsDownload.BenchmarkInstalling;
                AppendLog(StringsDownload.BenchmarkInstalling);
                try
                {
                    if (installPython) AppendLog(await Task.Run(BenchmarkSetup.InstallRuntime));
                    if (torch || cuda) AppendLog(await Task.Run(() => BenchmarkSetup.InstallPackages(installTorch, installCuda)));
                    if (installClpeak) AppendLog(await Task.Run(BenchmarkSetup.InstallClpeak));
                    AppendLog(StringsDownload.BenchmarkInstalled);
                }
                finally { _progress.Style = ProgressBarStyle.Blocks; }
            });
        }

        private async Task RemoveBenchmarkAsync(bool scripts)
        {
            string label = scripts ? StringsDownload.RemoveBenchmarkScripts : StringsDownload.RemoveBenchmarkEnv;
            string targets = scripts ? string.Join(", ", BenchmarkSetup.ScriptNames) : ".venv-cu13, .python";
            if (MessageBox.Show(this, BenchmarkSetup.Folder + "\r\n" + targets,
                label, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
            await RunLocalAsync(async () =>
            {
                await Task.Run(() => BenchmarkSetup.RemovePython(scripts));
                AppendLog(label + ": " + targets);
            });
        }

        private async Task RunLocalAsync(Func<Task> work)
        {
            var host = FindForm() as MainForm;
            if (host != null && !host.TryBeginTask(this)) return;
            SetBusy(true);
            try
            {
                await work();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                ShowError(DrvMessages.Format(DrvMsg.Error, ex.Message), ex.ToString());
            }
            finally
            {
                try { await RefreshStatusAsync(); }
                finally
                {
                    host?.EndTask(this);
                    if (!IsDisposed) SetBusy(false);
                }
            }
        }

        private async Task SelectPreviousPackageAsync()
        {
            var store = new ConfigStore(Program.Paths.ConfigFile, Program.Log);
            AppConfig config = store.Load();
            ResolvedDriver previous = await Task.Run(
                () => new DriverStatusService(Program.Paths, config).FindPreviousWorkPackage());
            if (previous == null)
            {
                AppendLog(StringsDownload.PreviousPackageMissing);
                return;
            }
            if (MessageBox.Show(this, string.Format(StringsDownload.PreviousPackageConfirm, previous.Version, previous.Folder),
                Strings.AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.OK) return;

            ResolvedDriver package = await Task.Run(() => DriverFolderResolver.Resolve(previous.Folder));
            AppConfig latest = store.Load();
            if (latest.WorkDirectory != config.WorkDirectory || latest.WorkInf != config.WorkInf)
                throw new IOException(StringsDownload.PreviousPackageChanged);
            if (package.Version != previous.Version || package.InfPath != previous.InfPath)
                throw new IOException(StringsDownload.PreviousPackageChanged);
            latest.WorkDirectory = package.Folder;
            latest.WorkInf = package.InfPath;
            store.Save(latest);
            AppendLog(StringsDownload.PreviousPackageDone + package.Folder);
        }

        private async Task ApplyExtractedPatchAsync()
        {
            string patch, driver;
            using (var picker = new FolderBrowserDialog
            {
                Description = StringsDownload.PickExtractedPatch,
                SelectedPath = Directory.Exists(Program.Paths.DownloadsDirectory)
                    ? Program.Paths.DownloadsDirectory : Program.Paths.Root,
                ShowNewFolderButton = false
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                patch = picker.SelectedPath;
                picker.Description = StringsDownload.PickExtractedNvidia;
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                driver = picker.SelectedPath;
            }

            if (MessageBox.Show(this, string.Format(StringsDownload.ConfirmApplyPatch, patch, driver),
                StringsDownload.ButtonApplyPatch, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;

            await RunAsync((preparer, ct) => preparer.ApplyExtractedPatch(patch, driver, ct), canCancel: false);
        }

        private async Task DeleteFolderAsync()
        {
            string folder;
            using (var picker = new FolderBrowserDialog
            {
                Description = StringsDownload.DeleteFolderPrompt,
                SelectedPath = Program.Paths.Root,
                ShowNewFolderButton = false
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                folder = Path.GetFullPath(picker.SelectedPath);
            }
            ValidateCleanupPath(folder);
            if (MessageBox.Show(this, string.Format(StringsDownload.DeleteFolderConfirm, folder),
                Strings.AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.OK) return;

            await Task.Run(() =>
            {
                ValidateCleanupPath(folder);
                FileSystem.DeleteDirectory(folder, UIOption.AllDialogs, RecycleOption.SendToRecycleBin,
                    UICancelOption.ThrowException);
            });
            AppendLog(StringsDownload.DeleteFolderDone + folder);
        }

        private static void ValidateCleanupPath(string folder)
        {
            string root = Path.GetPathRoot(folder);
            if (root.Length != 3 || root[1] != ':' || new DriveInfo(root).DriveType != DriveType.Fixed
                || folder.IndexOf('~') >= 0 || folder.Substring(2).IndexOf(':') >= 0
                || ContainsPath(folder, root))
                throw new IOException(StringsDownload.DeleteFolderProtected);

            for (var part = new DirectoryInfo(folder); part != null; part = part.Parent)
            {
                if ((File.GetAttributes(part.FullName) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException(StringsDownload.DeleteFolderProtected);
            }

            AppPaths paths = Program.Paths;
            var config = new ConfigStore(paths.ConfigFile, Program.Log).Load();
            string[] protectedTrees =
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                Path.Combine(root, "$Recycle.Bin"), Path.Combine(root, "System Volume Information"),
                paths.UnlockerDirectory, config.WorkDirectory, config.GameDirectory
            };
            foreach (string path in protectedTrees)
            {
                if (ContainsPath(folder, path) || ContainsPath(path, folder))
                    throw new IOException(StringsDownload.DeleteFolderProtected);
            }
            foreach (string path in new[]
            {
                paths.Root, paths.ConfigFile, AppDomain.CurrentDomain.BaseDirectory,
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), config.WorkInf, config.GameInf
            })
            {
                if (ContainsPath(folder, path)) throw new IOException(StringsDownload.DeleteFolderProtected);
            }
        }

        private static bool ContainsPath(string parent, string path)
        {
            if (string.IsNullOrWhiteSpace(parent) || string.IsNullOrWhiteSpace(path)) return false;
            string prefix = Path.GetFullPath(parent).TrimEnd('\\', '/');
            string target = Path.GetFullPath(path).TrimEnd('\\', '/');
            return string.Equals(prefix, target, StringComparison.OrdinalIgnoreCase)
                || target.StartsWith(prefix + "\\", StringComparison.OrdinalIgnoreCase);
        }

        private static Label StatusLabel(string text, int top)
        {
            return new Label
            {
                Text = text,
                Location = new Point(14, top),
                Size = new Size(670, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
        }

        // ---------- run ----------

        private async Task RunAsync(Action<DriverPreparer, CancellationToken> work, bool canCancel = true)
        {
            var host = FindForm() as MainForm;
            if (host != null && !host.TryBeginTask(this)) return;
            _cts = canCancel ? new CancellationTokenSource() : null;
            SetBusy(true);
            CancellationToken ct = _cts?.Token ?? CancellationToken.None;
            try
            {
                DriverPreparer preparer = CreatePreparer();
                await Task.Run(() => work(preparer, ct));
            }
            catch (OperationCanceledException)
            {
                AppendLog("  [i] " + StringsDownload.Cancelled);
                SetStatus(StringsDownload.Cancelled, Theme.Muted);
            }
            catch (PrepareException ex)
            {
                ShowError(DrvMessages.Format(ex.Code, ex.Args), ex.ToString());
            }
            catch (Exception ex)
            {
                ShowError(DrvMessages.Format(DrvMsg.Error, ex.Message), ex.ToString());
            }
            finally
            {
                CancellationTokenSource cts = _cts;
                _cts = null;
                cts?.Dispose();
                try
                {
                    if (!IsDisposed)
                    {
                        _btnCancel.Enabled = false;
                        await RefreshStatusAsync();
                    }
                }
                finally
                {
                    host?.EndTask(this);
                    if (!IsDisposed) SetBusy(false);
                }
                EventHandler handler = StatusChanged;
                if (handler != null) handler(this, EventArgs.Empty);
            }
        }

        private DriverPreparer CreatePreparer()
        {
            var downloader = new HttpDownloader();
            var extractor = new SevenZipExtractor(
                Path.Combine(Program.Paths.Root, DownloadConstants.ToolsDirectoryName), downloader);
            // The reporter writes the Vietnamese text to Program.Log itself, so the preparer gets no second log.
            return new DriverPreparer(
                Program.Paths,
                new ConfigStore(Program.Paths.ConfigFile, Program.Log),
                new UpdateStateStore(Program.Paths.UpdateStateFile),
                downloader,
                extractor,
                new UiReporter(this),
                NullLog.Instance);
        }

        private void SetBusy(bool busy)
        {
            _btnPrepare.Enabled = !busy;
            _btnUnlocker.Enabled = !busy;
            _btnUpdate.Enabled = !busy;
            _btnPreviousPackage.Enabled = !busy;
            _btnDeleteFolder.Enabled = !busy;
            _chkNvenc.Enabled = !busy;
            _chkRainCandy.Enabled = !busy;
            foreach (Button button in _componentButtons) button.Enabled = !busy;
            _btnCancel.Enabled = busy && _cts != null;
        }

        // ---------- status ----------

        private async Task RefreshStatusAsync()
        {
            DrvStatus status;
            try
            {
                status = await Task.Run(() =>
                {
                    AppConfig config = new ConfigStore(Program.Paths.ConfigFile, Program.Log).Load();
                    return new DriverStatusService(Program.Paths, config).Get();
                });
            }
            catch (Exception ex)
            {
                Program.Log.Write("Tải driver: status failed: " + ex);
                AppendLog("  [!] " + DrvMessages.Format(DrvMsg.Error, ex.Message));
                return;
            }
            ShowStatus(status);
        }

        private void ShowStatus(DrvStatus status)
        {
            if (status.Dart != null)
            {
                SetItem(_lblDart, DrvMessages.Format(DrvMsg.StatusDartraidenFound,
                    Path.GetFileName(status.Dart.Folder), status.Dart.Version), Theme.Green);
            }
            else
            {
                SetItem(_lblDart, DrvMessages.Format(DrvMsg.StatusDartraidenMissing), Theme.Danger);
            }

            if (status.Fix != null)
            {
                SetItem(_lblFix, DrvMessages.Format(DrvMsg.StatusFixFound,
                    Path.GetFileName(status.Fix.Folder), status.Fix.Version), Theme.Green);
            }
            else
            {
                SetItem(_lblFix, DrvMessages.Format(DrvMsg.StatusFixMissing), Theme.Danger);
            }

            UnlockerStatus unlocker = status.Unlocker;
            if (unlocker.Ok)
            {
                string suffix = string.IsNullOrEmpty(unlocker.Tag)
                    ? string.Empty
                    : string.Format(StringsDownload.UnlockerTagSuffix, unlocker.Tag);
                SetItem(_lblUnlocker, DrvMessages.Format(DrvMsg.StatusUnlockerOk, suffix), Theme.Green);
            }
            else
            {
                SetItem(_lblUnlocker, DrvMessages.Format(DrvMsg.StatusUnlockerMissing,
                    string.Join(", ", unlocker.Missing)), Theme.Danger);
            }
        }

        private static void SetItem(Label label, string text, Color color)
        {
            label.Text = text;
            label.ForeColor = color;
        }

        // ---------- UI helpers (UI thread only) ----------

        private void AppendLog(string text)
        {
            _writeLog(text);
        }

        private void SetStatus(string text, Color color)
        {
            _status.Text = "● " + text;
            _status.ForeColor = color;
        }

        private void ShowError(string message, string details)
        {
            Program.Log.Write("Tải driver: lỗi: " + details);
            AppendLog("  [!] LỖI: " + message);
            SetStatus(StringsDownload.ErrorPrefix + message, Theme.Danger);
        }

        private void PostToUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { }
        }

        /// <summary>Receives Core messages on a worker thread and marshals them to the UI thread.</summary>
        private sealed class UiReporter : IPrepareReporter
        {
            private readonly DownloadDriverTab _tab;

            public UiReporter(DownloadDriverTab tab)
            {
                _tab = tab;
            }

            public void Log(DrvMsg msg, params string[] args)
            {
                string text = DrvMessages.Format(msg, args);
                if (DrvMessages.IsBareError(msg)) text = "  [!] LỖI: " + text;

                Program.Log.Write("Tải driver: " + text);
                _tab.PostToUi(() => _tab.AppendLog(text));
            }

            public void Progress(int percent, DrvMsg status, params string[] args)
            {
                string text = DrvMessages.Format(status, args);
                Color color = ColorOf(status);
                _tab.PostToUi(() =>
                {
                    if (percent >= 0)
                    {
                        int value = Math.Max(0, Math.Min(100, percent));
                        _tab._progress.Value = value;
                        _tab._percent.Text = value + "%";
                    }
                    _tab.SetStatus(text, color);
                });
            }

            private static Color ColorOf(DrvMsg status)
            {
                switch (status)
                {
                    case DrvMsg.StatusDoneOk:
                    case DrvMsg.StatusAllItemsPresent:
                    case DrvMsg.StatusUpdateCheckedComplete:
                    case DrvMsg.StatusUnlockerDownloaded:
                        return Theme.Green;
                    case DrvMsg.StatusDoneWithErrors:
                        return Theme.Danger;
                    case DrvMsg.StatusNoItemsToUpdate:
                        return Theme.Muted;
                    default:
                        return Theme.Blue;
                }
            }
        }
    }
}
