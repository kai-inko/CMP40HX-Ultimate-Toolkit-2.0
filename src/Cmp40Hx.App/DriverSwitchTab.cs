using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Cmp40Hx.Core;
using Cmp40Hx.Native;

namespace Cmp40Hx.App
{
    internal sealed class DriverSwitchTab : UserControl
    {
        private readonly Label _mode = new Label();
        private readonly TextBox _summary = Theme.LogBox();
        private readonly ComboBox _target = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox _closed = new CheckBox { Text = "Tôi đã đóng game và các ứng dụng đang dùng GPU" };
        private readonly DarkProgressBar _progress = new DarkProgressBar { Style = ProgressBarStyle.Blocks };
        private readonly Label _result = new Label { AutoEllipsis = true };
        private readonly Button _apply = Theme.FlatButton("Chuyển hồ sơ driver", Theme.Blue);
        private readonly Button _refresh = Theme.FlatButton("Làm mới", Theme.Navy);
        private readonly Button _setup = Theme.FlatButton("Thiết lập driver...", Theme.Navy);
        private DriverStatus _status;
        private ResolvedDriver _work;
        private ResolvedDriver _game;
        private bool _busy;
        private bool _rebootPending;

        public DriverSwitchTab()
        {
            const AnchorStyles stretch = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Size = new Size(720, 520);
            var banner = new Panel { BackColor = Theme.Navy };
            Place(this, banner, 24, 12, 672, 100);
            Place(banner, new Label { Text = "Chuyển hồ sơ driver", Font = Theme.Title, ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter, Anchor = stretch }, 16, 12, 640, 42);
            _mode.ForeColor = Color.White;
            _mode.TextAlign = ContentAlignment.MiddleCenter;
            Place(banner, _mode, 16, 54, 640, 32);
            var statusBox = Theme.Group("TRẠNG THÁI HIỆN TẠI");
            Place(this, statusBox, 24, 124, 672, 116);
            Place(statusBox, _summary, 14, 22, 644, 82);
            var warning = new Label { Text = "Đóng game và mọi ứng dụng dùng GPU trước khi chuyển.",
                ForeColor = Theme.Orange,
                TextAlign = ContentAlignment.MiddleCenter, Anchor = stretch };
            var targetLabel = new Label { Text = "Hồ sơ đích:", TextAlign = ContentAlignment.MiddleLeft };
            Place(this, warning, 24, 252, 672, 38);
            Place(this, targetLabel, 24, 302, 105, 26);
            _target.AccessibleName = "Hồ sơ đích";
            _target.Items.AddRange(new object[] { "Work", "Game" });
            Place(this, _target, 136, 302, 560, 26);
            Place(this, _closed, 24, 336, 672, 30);
            Place(this, _apply, 24, 370, 252, 34);
            Place(this, _refresh, 284, 370, 120, 34);
            Place(this, _setup, 412, 370, 220, 34);
            Place(this, _progress, 24, 414, 672, 12);
            Place(this, _result, 24, 432, 672, 24);

            banner.Anchor = _mode.Anchor = statusBox.Anchor = _summary.Anchor = stretch;
            _target.Anchor = _closed.Anchor = _progress.Anchor = _result.Anchor = stretch;

            SizeChanged += (s, e) =>
            {
                int extra = Math.Max(0, Math.Min(54, ClientSize.Height - 520));
                statusBox.Height = 116 + extra;
                _summary.Height = 82 + extra;
                warning.Top = 252 + extra;
                targetLabel.Top = _target.Top = 302 + extra;
                _closed.Top = 336 + extra;
                _apply.Top = _refresh.Top = _setup.Top = 370 + extra;
                _progress.Top = 414 + extra;
                _result.Top = 432 + extra;
            };

            _setup.Click += async (s, e) => await RunAsync(ShowSettingsAsync);
            _refresh.Click += async (s, e) => await RunAsync(RefreshAsync);
            _apply.Click += async (s, e) => await InstallAsync();
            _target.SelectedIndexChanged += (s, e) => UpdateControls();
            _closed.CheckedChanged += (s, e) => UpdateControls();
            VisibleChanged += async (s, e) => { if (Visible) await RunAsync(RefreshAsync); };
            UpdateControls();
        }

        private static ConfigStore Store() => new ConfigStore(Program.Paths.ConfigFile, Program.Log);
        private DriverProfile Target => _target.SelectedIndex == 0 ? DriverProfile.Work :
            _target.SelectedIndex == 1 ? DriverProfile.Game : DriverProfile.None;

        private ResolvedDriver Package(DriverProfile profile) =>
            profile == DriverProfile.Work ? _work : profile == DriverProfile.Game ? _game : null;

        private void UpdateControls()
        {
            _setup.Enabled = _refresh.Enabled = !_busy;
            _closed.Enabled = _target.Enabled = !_busy && !_rebootPending && _status?.Device != null;
            _apply.Enabled = _target.Enabled && _closed.Checked && Package(Target) != null;
        }

        private async Task RunAsync(Func<Task> work)
        {
            var host = FindForm() as MainForm;
            if (_busy || (host != null && !host.TryBeginTask(this))) return;
            _busy = true;
            _progress.Style = ProgressBarStyle.Marquee;
            UpdateControls();
            try { await work(); }
            catch (Exception ex)
            {
                _result.Text = "Thao tác thất bại.";
                Program.Log.Write("Chuyển driver: " + ex);
                MessageBox.Show(this, ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _busy = false;
                host?.EndTask(this);
                if (!IsDisposed)
                {
                    _progress.Style = ProgressBarStyle.Blocks;
                    UpdateControls();
                }
            }
        }

        private async Task RefreshAsync()
        {
            _status = null;
            _closed.Checked = false;
            _mode.Text = "Đang đọc trạng thái...";
            _summary.Clear();
            var state = await Task.Run(() =>
            {
                var config = Store().Load();
                return new
                {
                    Status = ProfileDetector.Evaluate(new WmiCmpDeviceProvider().Find(), config),
                    Work = CompatibleDriverPackage.Resolve(config.WorkInf),
                    Game = CompatibleDriverPackage.Resolve(config.GameInf)
                };
            });
            _status = state.Status;
            _work = state.Work;
            _game = state.Game;
            var device = _status.Device;
            bool ambiguous = _work != null && _game != null && DriverVersions.AreSame(_work.Version, _game.Version);
            _mode.Text = device == null ? Strings.DeviceNotFound : !device.HasDriver ? Strings.NoDriver
                : ambiguous || Package(_status.Current) == null ? "Không xác định hồ sơ theo phiên bản"
                : "Phiên bản hiện tại khớp hồ sơ " + _status.Current;
            _summary.Text = (device == null ? Strings.DeviceNotFound
                : $"{device.Description} | {device.Version} | {device.PublishedName} | Mã trạng thái: {device.ProblemCode}")
                + "\r\nWork: " + Describe(_work) + "\r\nGame: " + Describe(_game);
            DriverProfile suggested = CompatibleDriverPackage.Suggest(_status, _work, _game);
            _target.SelectedIndex = suggested == DriverProfile.Work ? 0 : suggested == DriverProfile.Game ? 1 : -1;
        }

        private static string Describe(ResolvedDriver package) => package == null
            ? "Chưa chọn INF tương thích CMP 40HX"
            : package.Version + " | " + package.InfPath;

        private async Task ShowSettingsAsync()
        {
            using (var settings = new DriverSettingsDialog(Store()))
            {
                if (settings.ShowDialog(this) != DialogResult.OK) return;
            }
            _result.Text = "Đã lưu hồ sơ Work và Game.";
            await RefreshAsync();
        }

        private async Task InstallAsync()
        {
            DriverProfile target = Target;
            var package = Package(target);
            if (!_apply.Enabled || package == null) return;
            var before = _status.Device;
            if (MessageBox.Show(this, $"Cài driver {target} ({package.Version}) cho các thiết bị CMP 40HX khớp ID?\n\n"
                + package.InfPath + "\n\nChỉ tiếp tục nếu bạn tin cậy gói driver. Màn hình có thể nhấp nháy hoặc cần khởi động lại.",
                Strings.AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.OK) return;

            _closed.Checked = false;
            await RunAsync(async () =>
            {
                try
                {
                    _result.Text = "Đang cài driver...";
                    bool reboot = await Task.Run(() =>
                    {
                        var config = Store().Load();
                        var candidate = CompatibleDriverPackage.Resolve(target == DriverProfile.Work ? config.WorkInf : config.GameInf);
                        var device = new WmiCmpDeviceProvider().Find();
                        if (candidate == null || candidate.InfPath != package.InfPath || candidate.Version != package.Version
                            || device == null || device.InstanceId != before.InstanceId
                            || device.PublishedName != before.PublishedName || device.Version != before.Version)
                            throw new InvalidOperationException("Driver hoặc thiết bị đã thay đổi. Hãy làm mới rồi thử lại.");
                        Program.Log.Write("Installing compatible CMP 40HX driver: " + candidate.InfPath);
                        return NativeDriverApi.ForceInstall(Cmp40HxConstants.HardwareId, candidate.InfPath);
                    });
                    _rebootPending = reboot;
                    _result.Text = reboot ? "Windows yêu cầu khởi động lại. Hãy lưu công việc trước."
                        : "Windows báo đã cài đặt. Đối chiếu phiên bản trong trạng thái.";
                    Program.Log.Write("Compatible CMP 40HX driver install returned; reboot required: " + reboot);
                }
                finally
                {
                    try { await RefreshAsync(); }
                    catch (Exception ex)
                    {
                        _mode.Text = "Không thể đọc lại trạng thái. Hãy bấm Làm mới.";
                        Program.Log.Write("Chuyển driver: refresh after install: " + ex);
                    }
                }
            });
        }

        private static void Place(Control parent, Control child, int x, int y, int width, int height)
        {
            child.SetBounds(x, y, width, height);
            parent.Controls.Add(child);
        }
    }
}
