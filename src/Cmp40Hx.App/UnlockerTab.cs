using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    /// <summary>
    /// Tab "Quản lý Unlocker". Every action asks first, runs only when the operator presses its button, and
    /// logs live to section 3. The unlocker programs themselves are unverified: see UPDATE-NOTES.md.
    /// </summary>
    internal sealed class UnlockerTab : UserControl
    {
        private const int OptGsp = 0, OptRebar = 1, OptAutostart = 2, OptPcie = 3, OptDefender = 4,
            OptEfi = 5, OptDrivers = 6, OptFastStartup = 7, OptHighPerformance = 8;

        private readonly Action _openSavedReport;
        private readonly UnlockerLocations _locations;
        private readonly UnlockerInstallDetector _detector;
        private readonly LogTranslator _translator = new LogTranslator(StringsUnlocker.LogPhrases);
        private readonly List<Control> _actions = new List<Control>();
        private readonly CheckBox[] _boxes = new CheckBox[9];
        private readonly RadioButton _unload;
        private readonly RadioButton _retry;
        private readonly RadioButton _watchdog;
        private readonly CheckBox _stage2;
        private readonly NumericUpDown _retryCount;
        private readonly NumericUpDown _interval;
        private readonly Button _stop;
        private readonly Action<string> _writeLog;
        private CancellationTokenSource _cts;

        public UnlockerTab(Action openSavedReport, Action<string> writeLog)
        {
            _writeLog = writeLog;
            const AnchorStyles stretch = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Size = new Size(720, 538);
            _openSavedReport = openSavedReport ?? (() => { });
            _locations = new UnlockerLocations(Program.Paths);
            _detector = new UnlockerInstallDetector(new WindowsUnlockPolicyRegistry(),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            AutoScroll = true;
            BackColor = Theme.Background;
            Font = Theme.Base;

            // ---- 1. components and environment ----
            GroupBox components = Theme.Group(StringsUnlocker.ComponentsGroup);
            Add(this, components, 12, 6, 696, 232);
            components.Anchor = stretch;
            Add(components, new Label { Text = StringsUnlocker.Intro }, 12, 22, 415, 20);

            UnlockSelection defaults = UnlockSelection.Defaults();
            bool[] initial =
            {
                defaults.Gsp, defaults.Rebar, defaults.Autostart, defaults.PcieLinkPowerSaving, defaults.Defender,
                defaults.Efi, defaults.Drivers, defaults.FastStartup, defaults.HighPerformance
            };
            for (int i = 0; i < _boxes.Length; i++)
            {
                _boxes[i] = new CheckBox { Text = StringsUnlocker.Options[i], Checked = initial[i] };
                Add(components, _boxes[i], i < 5 ? 50 : 380, 44 + 26 * (i % 5), 300, 24);
                _actions.Add(_boxes[i]);
            }

            Button inspect = NewButton(StringsUnlocker.InspectButton, Theme.Navy);
            Add(components, inspect, 434, 18, 248, 25);
            inspect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Button installSelected = NewButton(StringsUnlocker.InstallSelectedButton, Theme.Blue);
            Button installFull = NewButton(StringsUnlocker.InstallFullButton, Theme.Navy);
            AddActionRow(components, 190, 34, installSelected, installFull);

            Button check = Theme.FlatButton(StringsUnlocker.CheckButton, Theme.Blue);
            Button savedReport = Theme.FlatButton(StringsUnlocker.SavedReportButton, Theme.Navy);
            _stop = Theme.FlatButton(StringsUnlocker.StopButton, Theme.Orange);
            _stop.Enabled = false;
            var advanced = Theme.FlatButton(Strings.ShowAdvancedActions, Theme.Navy);
            AddActionRow(this, 244, 34, check, savedReport, _stop, advanced);
            _actions.Add(check);

            // ---- 2. Gen2 policy and maintenance ----
            GroupBox policy = Theme.Group(StringsUnlocker.PolicyGroup);
            Add(this, policy, 12, 290, 696, 236);
            policy.Anchor = stretch;
            Add(policy, new Label { Text = StringsUnlocker.PolicyIntro }, 12, 22, 670, 20);
            _unload = new RadioButton { Text = StringsUnlocker.StrategyUnload, Checked = true };
            _retry = new RadioButton { Text = StringsUnlocker.StrategyRetry };
            _watchdog = new RadioButton { Text = StringsUnlocker.StrategyWatchdog };
            _stage2 = new CheckBox { Text = StringsUnlocker.Stage2 };
            Add(policy, _unload, 110, 58, 220, 22);
            Add(policy, _retry, 340, 58, 140, 22);
            Add(policy, _watchdog, 490, 58, 180, 22);
            Add(policy, _stage2, 60, 94, 600, 24);
            Add(policy, new Label { Text = StringsUnlocker.RetryCountLabel }, 14, 129, 110, 24);
            _retryCount = new NumericUpDown
            {
                Minimum = 0, Maximum = UnlockPolicy.MaxRetryCount, Value = 3, AccessibleName = StringsUnlocker.RetryCountLabel
            };
            Add(policy, _retryCount, 125, 126, 65, 24);
            Add(policy, new Label { Text = StringsUnlocker.IntervalLabel }, 205, 129, 110, 24);
            _interval = new NumericUpDown
            {
                Minimum = UnlockPolicy.MinIntervalMinutes, Maximum = UnlockPolicy.MaxIntervalMinutes, Value = 1,
                AccessibleName = StringsUnlocker.IntervalLabel
            };
            Add(policy, _interval, 320, 126, 70, 24);
            Add(policy, new Label { Text = StringsUnlocker.MinutesLabel }, 395, 129, 50, 24);
            _actions.AddRange(new Control[] { _unload, _retry, _watchdog, _stage2, _retryCount, _interval });

            Button savePolicy = NewButton(StringsUnlocker.SavePolicyButton, Theme.Blue);
            Button runNow = NewButton(StringsUnlocker.RunNowButton, Theme.Navy);
            Button runInstall = NewButton(StringsUnlocker.RunInstallButton, Theme.Navy);
            AddActionRow(policy, 156, 34, savePolicy, runNow, runInstall);
            Button uninstall = NewButton(StringsUnlocker.UninstallButton, Theme.Orange);
            Add(policy, uninstall, 12, 196, 248, 32);

            policy.Visible = false;
            bool expanded = false;
            advanced.Click += (s, e) =>
            {
                expanded = !expanded;
                policy.Visible = expanded;
                advanced.Text = expanded ? Strings.HideAdvancedActions : Strings.ShowAdvancedActions;
            };

            inspect.Click += OnInspect;
            installSelected.Click += OnInstallSelected;
            installFull.Click += OnInstallFull;
            savePolicy.Click += (s, e) => SavePolicy(false);
            runNow.Click += OnRunGen2Now;
            runInstall.Click += OnRunGen2AndInstall;
            check.Click += OnCheck;
            savedReport.Click += (s, e) => _openSavedReport();
            _stop.Click += OnStop;
            uninstall.Click += OnUninstall;

            LoadPolicy();
            LogInitialState();
        }

        private static void AddActionRow(Control parent, int top, int height, params Button[] buttons)
        {
            var row = new TableLayoutPanel { ColumnCount = buttons.Length, RowCount = 1 };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            for (int i = 0; i < buttons.Length; i++)
            {
                row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / buttons.Length));
                buttons[i].Dock = DockStyle.Fill;
                buttons[i].Margin = new Padding(i == 0 ? 0 : 4, 0, i == buttons.Length - 1 ? 0 : 4, 0);
                row.Controls.Add(buttons[i], i, 0);
            }
            Add(parent, row, 12, top, parent.Width - 24, height);
            void FitRow() => row.Width = Math.Min(1008 * row.DeviceDpi / 96, Math.Max(0, parent.ClientSize.Width - 24));
            parent.ClientSizeChanged += (s, e) => FitRow();
            FitRow();
        }

        // ================= installer steps =================

        private async void OnInstallSelected(object sender, EventArgs e)
        {
            UnlockSelection selection = ReadSelection();
            if (!selection.Any) { AppendLog(StringsUnlocker.NothingSelected); return; }
            IList<UnlockStep> steps = UnlockInstallPlan.Build(selection);
            if (steps.Count == 0) { AppendLog(StringsUnlocker.OnlyFullInstallItems); return; }

            bool usesInstaller = steps.Any(step => UnlockInstallPlan.InstallerArguments(step) != null);
            if (usesInstaller && !RequireProgram(_locations.InstallerExe)) return;
            if (!Confirm(StringsUnlocker.ConfirmSelected(steps.Select(StringsUnlocker.StepName), selection.NeedsFullInstall))) return;
            if (usesInstaller && !ConfirmInstallerBuild()) return;

            await RunBusyAsync(async cancel =>
            {
                Program.Log.Write("Unlocker tab: install selected (" + string.Join(", ", steps) + ")");
                AppendLog(StringsUnlocker.SelectedTitle);
                var summary = new List<string>();
                bool anyFailed = false;
                foreach (UnlockStep step in steps)
                {
                    cancel.ThrowIfCancellationRequested();
                    if (!await RunStepAsync(step, cancel, summary)) anyFailed = true;
                }
                if (selection.NeedsFullInstall) AppendLog(StringsUnlocker.DriversEfiNote);
                AppendBlock(StringsUnlocker.InstallSummary(summary, anyFailed));
                AppendLog(StringsUnlocker.RebootHint);
                AppendLog(StringsUnlocker.CheckHint);
            });
        }

        private async Task<bool> RunStepAsync(UnlockStep step, CancellationToken cancel, List<string> summary)
        {
            string name = StringsUnlocker.StepName(step);
            string[] arguments = UnlockInstallPlan.InstallerArguments(step);
            AppendLog("== " + name + " ==");
            bool ok;
            try
            {
                if (arguments != null)
                {
                    int code = await RunProgramAsync(_locations.InstallerExe, arguments, cancel);
                    AppendLog(StringsUnlocker.ExitCode(code));
                    ok = code == 0;
                }
                else
                {
                    await Task.Run(() => WindowsPowerSteps.Run(step), cancel);
                    ok = true;
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                Program.Log.Write("Unlocker step " + step + " failed: " + ex);
                AppendLog(StringsUnlocker.ErrorPrefix + ex.Message);
                ok = false;
            }
            summary.Add((ok ? "✔ " : "✖ ") + name);
            return ok;
        }

        private async void OnInstallFull(object sender, EventArgs e)
        {
            if (!RequireProgram(_locations.InstallerExe)) return;
            if (!Confirm(StringsUnlocker.ConfirmFullInstall) || !ConfirmInstallerBuild()) return;

            await RunBusyAsync(async cancel =>
            {
                Program.Log.Write("Unlocker tab: full install");
                AppendLog(StringsUnlocker.FullInstallTitle);
                int code = await RunProgramAsync(_locations.InstallerExe, UnlockInstallPlan.FullInstallArguments, cancel);
                AppendLog(StringsUnlocker.ExitCode(code));
                AppendLog(StringsUnlocker.FullInstallNote);
                AppendLog(StringsUnlocker.RebootHint);
                AppendLog(StringsUnlocker.CheckHint);
            });
        }

        // ================= Gen2 =================

        private async void OnRunGen2Now(object sender, EventArgs e)
        {
            if (!RequireProgram(_locations.InstallerExe)) return;
            if (!Confirm(StringsUnlocker.ConfirmGen2Now) || !ConfirmInstallerBuild()) return;

            await RunBusyAsync(async cancel =>
            {
                Program.Log.Write("Unlocker tab: Gen2 now");
                AppendLog(StringsUnlocker.Gen2NowTitle);
                int code = await RunProgramAsync(_locations.InstallerExe, UnlockInstallPlan.Gen2RunArguments, cancel);
                AppendLog(StringsUnlocker.ExitCode(code));
                AppendLog(StringsUnlocker.CheckHint);
            });
        }

        private async void OnRunGen2AndInstall(object sender, EventArgs e)
        {
            if (!RequireProgram(_locations.InstallerExe)) return;
            if (!Confirm(StringsUnlocker.ConfirmGen2Install) || !ConfirmInstallerBuild()) return;

            await RunBusyAsync(async cancel =>
            {
                Program.Log.Write("Unlocker tab: Gen2 and autostart");
                AppendLog(StringsUnlocker.Gen2InstallTitle);
                if (!SavePolicy(true)) return;

                AppendLog(StringsUnlocker.Gen2Step1);
                int code = await RunProgramAsync(_locations.InstallerExe, UnlockInstallPlan.Gen2RunArguments, cancel);
                AppendLog(StringsUnlocker.ExitCode(code));
                if (code != 0) return;

                AppendLog(StringsUnlocker.Gen2Step2);
                if (!_detector.HasDriverBackup())
                {
                    AppendLog(StringsUnlocker.Gen2NoBackup1);
                    AppendLog(StringsUnlocker.Gen2NoBackup2);
                    return;
                }
                code = await RunProgramAsync(_locations.InstallerExe,
                    UnlockInstallPlan.InstallerArguments(UnlockStep.RegisterGen2Autostart), cancel);
                AppendLog(StringsUnlocker.ExitCode(code));
                AppendLog(StringsUnlocker.CheckHint);
            });
        }

        // ================= check, inspect, uninstall =================

        private async void OnCheck(object sender, EventArgs e)
        {
            if (!RequireProgram(_locations.CheckerExe)) return;
            if (!Confirm(StringsUnlocker.ConfirmCheck)) return;

            await RunBusyAsync(async cancel =>
            {
                Program.Log.Write("Unlocker tab: check");
                AppendLog(StringsUnlocker.CheckTitle);
                AppendLog(StringsUnlocker.CheckRunning);
                var runner = new DiagnoseCheckRunner(_locations,
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Program.Log);
                DiagnoseCheckResult result = await Task.Run(() => runner.Run(cancel), cancel);
                AppendLog(StringsUnlocker.ExitCode(result.ExitCode));
                if (!result.ReportIsFresh)
                {
                    AppendLog(StringsUnlocker.CheckStale);
                    AppendLog(result.ReportPath);
                    return;
                }
                AppendBlock(StringsUnlocker.CheckSummary(result.Report));
            }, canCancel: true);
        }

        private async void OnInspect(object sender, EventArgs e)
        {
            await RunBusyAsync(async cancel =>
            {
                AppendLog(StringsUnlocker.Inspecting + _locations.InstallerExe);
                try
                {
                    string hash = await Task.Run(() => InstallerIdentity.ReadSha256(_locations), cancel);
                    if (hash == null) { AppendLog(StringsUnlocker.InspectNotFound); return; }
                    AppendLog(hash == InstallerIdentity.InspectedSha256 ? StringsUnlocker.InspectMatch : StringsUnlocker.InspectMismatch);
                    AppendLog("SHA-256: " + hash);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    AppendLog(StringsUnlocker.InspectUnreadable + ex.Message);
                }
            });
        }

        private async void OnUninstall(object sender, EventArgs e)
        {
            if (!RequireProgram(_locations.UninstallerExe)) return;
            if (!Confirm(StringsUnlocker.ConfirmUninstall)) return;

            await RunBusyAsync(async cancel =>
            {
                Program.Log.Write("Unlocker tab: uninstall");
                AppendLog(StringsUnlocker.UninstallTitle);
                int code = await RunProgramAsync(_locations.UninstallerExe, UnlockInstallPlan.FullInstallArguments, cancel);
                AppendLog(StringsUnlocker.ExitCode(code));
                if (code != 0) return;
                AppendLog(StringsUnlocker.UninstallDone);
                await OfferDefenderRestoreAsync();
                AppendLog(StringsUnlocker.UninstallPowerNote);
                AppendLog(StringsUnlocker.CheckHint);
            });
        }

        private async Task OfferDefenderRestoreAsync()
        {
            try
            {
                bool enabled = await Task.Run(() => WindowsPowerSteps.IsDefenderRealtimeEnabled());
                if (enabled) return;
                if (MessageBox.Show(this, StringsUnlocker.AskDefenderRestore, Strings.AppTitle,
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                await Task.Run(() => WindowsPowerSteps.EnableDefenderRealtime());
                AppendLog(StringsUnlocker.DefenderRestored);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                AppendLog(StringsUnlocker.DefenderCheckFailed + ex.Message);
            }
        }

        // ================= policy =================

        private UnlockPolicy ReadPolicy()
        {
            return new UnlockPolicy
            {
                Strategy = _retry.Checked ? DriverStrategy.Retry : _watchdog.Checked ? DriverStrategy.Watchdog : DriverStrategy.Unload,
                Gen2AutoHard = _stage2.Checked,
                RetryCount = (int)_retryCount.Value,
                RetryIntervalMinutes = (int)_interval.Value
            };
        }

        private void ShowPolicy(UnlockPolicy policy)
        {
            _unload.Checked = policy.Strategy == DriverStrategy.Unload;
            _retry.Checked = policy.Strategy == DriverStrategy.Retry;
            _watchdog.Checked = policy.Strategy == DriverStrategy.Watchdog;
            _stage2.Checked = policy.Gen2AutoHard;
            _retryCount.Value = UnlockPolicy.ClampRetryCount(policy.RetryCount);
            _interval.Value = UnlockPolicy.ClampInterval(policy.RetryIntervalMinutes);
        }

        /// <summary>Reads the live policy when the unlocker key exists, otherwise the toolkit's draft.</summary>
        private void LoadPolicy()
        {
            try
            {
                var registry = new WindowsUnlockPolicyRegistry();
                ShowPolicy(registry.KeyExists()
                    ? new UnlockPolicyStore(registry).Load()
                    : new UnlockPolicyDraftStore(Program.Paths).Load());
            }
            catch (Exception ex)
            {
                Program.Log.Write("Policy load failed: " + ex);
                AppendLog(StringsUnlocker.PolicyLoadFailed + ex.Message);
            }
        }

        /// <summary>
        /// Always saves the draft. The live registry policy is written only when its key already exists, or when
        /// <paramref name="forceLive"/> is set: creating HKLM\SOFTWARE\40HXUnlock makes the unlocker count as installed,
        /// which blocks the switch to the game driver.
        /// </summary>
        private bool SavePolicy(bool forceLive)
        {
            UnlockPolicy policy = ReadPolicy();
            try
            {
                new UnlockPolicyDraftStore(Program.Paths).Save(policy);
                AppendLog(StringsUnlocker.PolicyDraftSaved);
                var registry = new WindowsUnlockPolicyRegistry();
                if (forceLive || registry.KeyExists())
                {
                    new UnlockPolicyStore(registry).Save(policy);
                    AppendLog(StringsUnlocker.PolicyLiveSaved);
                }
                else
                {
                    AppendLog(StringsUnlocker.PolicyDraftOnly);
                }
                return true;
            }
            catch (Exception ex)
            {
                Program.Log.Write("Policy save failed: " + ex);
                AppendLog(StringsUnlocker.PolicySaveFailed + ex.Message);
                return false;
            }
        }

        // ================= plumbing =================

        private UnlockSelection ReadSelection()
        {
            return new UnlockSelection
            {
                Gsp = _boxes[OptGsp].Checked,
                Rebar = _boxes[OptRebar].Checked,
                Autostart = _boxes[OptAutostart].Checked,
                PcieLinkPowerSaving = _boxes[OptPcie].Checked,
                Defender = _boxes[OptDefender].Checked,
                Efi = _boxes[OptEfi].Checked,
                Drivers = _boxes[OptDrivers].Checked,
                FastStartup = _boxes[OptFastStartup].Checked,
                HighPerformance = _boxes[OptHighPerformance].Checked
            };
        }

        private Task<int> RunProgramAsync(string exe, IEnumerable<string> arguments, CancellationToken cancel)
        {
            var runner = new InstallerRunner(Program.Log);
            return Task.Run(() => runner.Run(exe, arguments, _locations.Directory,
                line => PostLog(_translator.Translate(line)), cancel), cancel);
        }

        private async Task RunBusyAsync(Func<CancellationToken, Task> work, bool canCancel = false)
        {
            var host = FindForm() as MainForm;
            if (host != null && !host.TryBeginTask(this)) return;
            var cts = canCancel ? new CancellationTokenSource() : null;
            _cts = cts;
            SetBusy(true);
            try
            {
                await work(cts?.Token ?? CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                AppendLog(StringsUnlocker.Stopped);
            }
            catch (Exception ex)
            {
                Program.Log.Write("Unlocker tab failed: " + ex);
                AppendLog(StringsUnlocker.ErrorPrefix + ex.Message);
            }
            finally
            {
                _cts = null;
                cts?.Dispose();
                host?.EndTask(this);
                if (!IsDisposed) SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            foreach (Control control in _actions) control.Enabled = !busy;
            _stop.Enabled = busy && _cts != null;
        }

        private void OnStop(object sender, EventArgs e)
        {
            CancellationTokenSource cts = _cts;
            if (cts == null) return;
            try { cts.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        private bool RequireProgram(string path)
        {
            if (File.Exists(path)) return true;
            AppendLog(StringsUnlocker.Missing(path));
            return false;
        }

        /// <summary>Only the build whose hash was inspected runs without a second question.</summary>
        private bool ConfirmInstallerBuild()
        {
            string hash;
            try { hash = InstallerIdentity.ReadSha256(_locations); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                AppendLog(StringsUnlocker.InspectUnreadable + ex.Message);
                return false;
            }
            if (hash == null)
            {
                AppendLog(StringsUnlocker.Missing(_locations.InstallerExe));
                return false;
            }
            if (string.Equals(hash, InstallerIdentity.InspectedSha256, StringComparison.Ordinal)) return true;
            return MessageBox.Show(this, StringsUnlocker.HashMismatch(hash), Strings.AppTitle,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private bool Confirm(string text)
        {
            return MessageBox.Show(this, text, Strings.AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) == DialogResult.OK;
        }

        private void LogInitialState()
        {
            try { AppendLog(_detector.IsInstalled() ? StringsUnlocker.StateInstalled : StringsUnlocker.StateNotInstalled); }
            catch (Exception ex) { AppendLog(StringsUnlocker.StateUnknown + ex.Message); }
            foreach (string path in new[] { _locations.InstallerExe, _locations.CheckerExe, _locations.UninstallerExe })
            {
                if (!File.Exists(path)) AppendLog(StringsUnlocker.Missing(path));
            }
        }

        private void PostLog(string text)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke(new Action(() => AppendLog(text))); }
            catch (InvalidOperationException) { }
        }

        private void AppendLog(string text)
        {
            _writeLog(text);
        }

        private void AppendBlock(string text)
        {
            _writeLog(text);
        }

        private Button NewButton(string text, Color color)
        {
            var button = Theme.FlatButton(text, color);
            _actions.Add(button);
            return button;
        }

        private static void Add(Control parent, Control child, int x, int y, int width, int height)
        {
            child.SetBounds(x, y, width, height);
            parent.Controls.Add(child);
        }
    }
}
