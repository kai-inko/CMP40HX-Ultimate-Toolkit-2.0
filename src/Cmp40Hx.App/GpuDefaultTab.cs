using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    /// <summary>Tab "GPU mặc định": lists the display adapters and sets the DirectX / OpenGL default.</summary>
    internal sealed class GpuDefaultTab : UserControl
    {
        private readonly GpuScanner _scanner;
        private readonly DefaultGpuService _service;
        private readonly ListBox _list;
        private readonly Label _status;
        private readonly Action<string> _writeLog;
        private IList<GpuAdapter> _adapters = new List<GpuAdapter>();

        public GpuDefaultTab(Action<string> writeLog)
        {
            _writeLog = writeLog;
            const AnchorStyles stretch = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            var registry = new WindowsGpuRegistry();
            _scanner = new GpuScanner(registry);
            _service = new DefaultGpuService(registry);

            BackColor = Theme.Background;
            Font = Theme.Base;
            Size = new Size(720, 700);

            var title = new Label
            {
                Text = StringsGpu.Title,
                Font = Theme.Title,
                ForeColor = Theme.Navy,
                AutoSize = true,
                Location = new Point(12, 12)
            };
            var info = new Label
            {
                Text = StringsGpu.Info,
                ForeColor = Theme.Muted,
                Location = new Point(12, 42),
                Size = new Size(696, 34),
                Anchor = stretch
            };

            _list = new ListBox
            {
                Font = new Font("Consolas", 9F),
                Location = new Point(12, 82),
                Size = new Size(696, 150),
                IntegralHeight = false,
                HorizontalScrollbar = true,
                Anchor = stretch
            };

            Button scan = Theme.FlatButton(StringsGpu.ButtonScan, Theme.Navy);
            scan.SetBounds(12, 240, 200, 30);
            scan.Click += delegate { Rescan(); };

            Button openSettings = Theme.FlatButton(StringsGpu.ButtonOpenSettings, Theme.Navy);
            openSettings.SetBounds(220, 240, 290, 30);
            openSettings.Click += OnOpenSettings;

            var assignments = new TableLayoutPanel
            {
                Bounds = new Rectangle(12, 282, 696, 34),
                ColumnCount = 2,
                RowCount = 1
            };
            assignments.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            assignments.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            assignments.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            Button setDx = Theme.FlatButton(StringsGpu.ButtonSetDx, Theme.Blue);
            setDx.Dock = DockStyle.Fill;
            setDx.Margin = new Padding(0, 0, 4, 0);
            setDx.Click += OnSetDirectX;

            Button setGl = Theme.FlatButton(StringsGpu.ButtonSetGl, Theme.Blue);
            setGl.Dock = DockStyle.Fill;
            setGl.Margin = new Padding(4, 0, 0, 0);
            setGl.Click += OnSetOpenGl;
            assignments.Controls.Add(setDx, 0, 0);
            assignments.Controls.Add(setGl, 1, 0);

            _status = new Label
            {
                Text = StringsGpu.NotScanned,
                ForeColor = Theme.Muted,
                Location = new Point(12, 326),
                Size = new Size(696, 44),
                Anchor = stretch
            };

            Controls.AddRange(new Control[] { title, info, _list, scan, openSettings, assignments, _status });

            void FitContent()
            {
                int extra = Math.Max(0, Math.Min(110, ClientSize.Height - 420));
                _list.Height = 150 + extra;
                scan.Top = openSettings.Top = 240 + extra;
                assignments.Top = 282 + extra;
                assignments.Width = Math.Min(1008 * DeviceDpi / 96, Math.Max(0, ClientSize.Width - 2 * assignments.Left));
                _status.Top = 326 + extra;
            }
            ClientSizeChanged += (s, e) => FitContent();
            FitContent();

            AddLog(StringsGpu.TabReady);
            Rescan();
        }

        private void Rescan()
        {
            _list.Items.Clear();
            AddLog(StringsGpu.ScanHeader);
            try
            {
                _adapters = _scanner.Scan();
            }
            catch (Exception ex)
            {
                _adapters = new List<GpuAdapter>();
                Fail(StringsGpu.ScanFailed + ex.Message, ex);
                return;
            }

            if (_adapters.Count == 0)
            {
                SetStatus(StringsGpu.NoGpuFound, Theme.Danger);
                AddLog(StringsGpu.NoGpuFoundLog);
                return;
            }

            foreach (GpuAdapter a in _adapters)
            {
                string gl = a.HasOpenGl ? StringsGpu.OpenGlYes : StringsGpu.OpenGlNo;
                _list.Items.Add(string.Format(StringsGpu.AdapterLine, a.Description, a.DeviceId, gl));
                AddLog(string.Format(StringsGpu.AdapterLogLine, a.ClassSubkey, a.Description, a.DeviceId, gl));
            }
            _list.SelectedIndex = 0;
            SetStatus(string.Format(CultureInfo.CurrentCulture, StringsGpu.FoundCount, _adapters.Count), Theme.Muted);
        }

        private GpuAdapter Selected()
        {
            if (_list.SelectedIndex < 0 || _list.SelectedIndex >= _adapters.Count)
            {
                MessageBox.Show(StringsGpu.SelectFirst, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            return _adapters[_list.SelectedIndex];
        }

        private void OnSetDirectX(object sender, EventArgs e)
        {
            GpuAdapter adapter = Selected();
            if (adapter == null) return;
            try
            {
                AddLog(string.Format(StringsGpu.DxHeader, adapter.Description));
                _service.SetDirectXHighPerformance(adapter, entry => AddLog(GpuLogText.Format(entry)));
                AddLog(StringsGpu.DxDone);
                SetStatus(string.Format(StringsGpu.DxStatusDone, adapter.Description), Theme.Green);
            }
            catch (Exception ex)
            {
                Fail(ErrorText(ex), ex);
            }
        }

        private void OnSetOpenGl(object sender, EventArgs e)
        {
            GpuAdapter adapter = Selected();
            if (adapter == null) return;
            if (!adapter.HasOpenGl)
            {
                MessageBox.Show(string.Format(StringsGpu.NoOpenGlWarning, adapter.Description), Strings.AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult answer = MessageBox.Show(this, string.Format(StringsGpu.ConfirmOpenGl, adapter.Description),
                Strings.AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (answer != DialogResult.Yes) return;

            try
            {
                AddLog(string.Format(StringsGpu.GlHeader, adapter.Description));
                AddLog(string.Format(StringsGpu.GlDll64, adapter.GlPath));
                AddLog(string.Format(StringsGpu.GlDll32, adapter.GlPath32));
                _service.SetOpenGlIcd(_adapters, adapter, entry => AddLog(GpuLogText.Format(entry)));
                AddLog(StringsGpu.GlDone);
                SetStatus(string.Format(StringsGpu.GlStatusDone, adapter.Description), Theme.Green);
            }
            catch (Exception ex)
            {
                Fail(ErrorText(ex), ex);
            }
        }

        private void OnOpenSettings(object sender, EventArgs e)
        {
            AddLog(StringsGpu.OpenSettingsLog);
            try
            {
                Process.Start("ms-settings:display-advancedgraphics");
            }
            catch (Win32Exception ex)
            {
                MessageBox.Show(ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string ErrorText(Exception ex)
        {
            var toolkit = ex as ToolkitException;
            return toolkit != null && toolkit.Error == ToolkitError.GpuOpenGlMissing ? StringsGpu.OpenGlMissing : ex.Message;
        }

        private void Fail(string message, Exception ex)
        {
            Program.Log.Write("GPU mặc định failed: " + ex);
            AddLog(string.Format(StringsGpu.ErrorLog, message));
            SetStatus(string.Format(StringsGpu.ErrorStatus, message), Theme.Danger);
        }

        private void SetStatus(string text, Color color)
        {
            _status.Text = text;
            _status.ForeColor = color;
        }

        private void AddLog(string text)
        {
            _writeLog(text);
            Program.Log.Write("GPU mặc định: " + text);
        }
    }
}
