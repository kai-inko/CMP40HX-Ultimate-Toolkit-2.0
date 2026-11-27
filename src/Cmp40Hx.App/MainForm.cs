using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Cmp40Hx.App
{
    /// <summary>Legacy window layout, with the 2.0 diagnostics tab retained.</summary>
    internal sealed class MainForm : Form
    {
        private readonly List<UserControl> _taskViews = new List<UserControl>();
        private UserControl _activeTask;

        public MainForm()
        {
            Text = Strings.AppTitle;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            Font = Theme.Base;
            ClientSize = new Size(900, 650);
            MinimumSize = SizeFromClientSize(new Size(740, 500));
            BackColor = Theme.Background;

            Icon appIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (appIcon != null)
            {
                Icon = appIcon;
                Disposed += (s, e) => appIcon.Dispose();
            }

            var header = new Panel { Dock = DockStyle.Top, Size = new Size(ClientSize.Width, 68), BackColor = Theme.Navy };
            using (var stream = typeof(MainForm).Assembly.GetManifestResourceStream("Cmp40Hx.App.AppLogo.png"))
            using (var source = Image.FromStream(stream))
            {
                var logo = new Bitmap(source);
                header.Controls.Add(new PictureBox
                {
                    Image = logo,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Location = new Point(24, 10),
                    Size = new Size(64, 48)
                });
                Disposed += (s, e) => logo.Dispose();
            }
            header.Controls.Add(new Label
            {
                Text = Strings.HeaderTitle,
                Font = new Font("Segoe UI Semibold", 15F),
                AutoSize = true,
                Location = new Point(116, 7)
            });
            header.Controls.Add(new Label
            {
                Text = Strings.HeaderSubtitle,
                ForeColor = Theme.Muted,
                Location = new Point(118, 34),
                Size = new Size(ClientSize.Width - 142, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            var tabs = new DarkTabControl
            {
                Dock = DockStyle.Fill,
                SizeMode = TabSizeMode.FillToRight,
                Padding = new Point(10, 6),
                Multiline = true,
                Font = new Font("Segoe UI Semibold", 9.5F)
            };
            var log = new LiveLogTab();
            void OpenLog() { tabs.SelectedTab = log; }
            tabs.TabPages.Add(CreatePage(StringsDownload.TabTitle,
                new DownloadDriverTab(log.ForSource(StringsDownload.TabTitle)), 540));
            tabs.TabPages.Add(CreatePage("Chuyển driver", new DriverSwitchTab(), 520));
            tabs.TabPages.Add(CreatePage(StringsGpu.TabTitle,
                new GpuDefaultTab(log.ForSource(StringsGpu.TabTitle)), 420));
            var diagnosticsTab = new DiagnosticsTab(log.ForSource(Strings.TabDiagnostics), OpenLog);
            tabs.TabPages.Add(CreatePage(StringsUnlocker.TabTitle,
                new UnlockerTab(diagnosticsTab.ReadSavedReport, log.ForSource(StringsUnlocker.TabTitle)), 538));
            tabs.TabPages.Add(CreatePage(Strings.TabDiagnostics, diagnosticsTab, 530));
            tabs.TabPages.Add(log);

            Controls.Add(tabs);
            Controls.Add(header);
            FormClosing += (s, e) =>
            {
                if (_activeTask != null && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            };
            Theme.Apply(this);
            EnableResponsiveFonts();
        }

        private void EnableResponsiveFonts()
        {
            Size reference = ClientSize;
            var originals = new Dictionary<Control, Font>();
            var scaledFonts = new Dictionary<(Font, int), Font>();
            int previous = 100;

            void Capture(Control parent)
            {
                foreach (Control child in parent.Controls)
                {
                    if (child is Label || child is ButtonBase || child is GroupBox
                        || child is TextBoxBase || child is ListControl || child is TabControl
                        || child is UpDownBase)
                        originals.Add(child, child.Font);
                    Capture(child);
                }
            }

            Capture(this);
            ClientSizeChanged += (s, e) =>
            {
                if (WindowState == FormWindowState.Minimized) return;
                double ratio = (ClientSize.Width / (double)reference.Width
                    + ClientSize.Height / (double)reference.Height) / 2;
                // Small steps avoid re-laying out text on every pixel of a drag.
                int percent = 5 * Math.Max(19, Math.Min(22, (int)Math.Round(ratio * 20)));
                if (percent == previous) return;
                previous = percent;
                SuspendLayout();
                try
                {
                    foreach (var entry in originals)
                    {
                        if (entry.Key.IsDisposed) continue;
                        Font font = entry.Value;
                        if (percent != 100 && !scaledFonts.TryGetValue((entry.Value, percent), out font))
                        {
                            font = new Font(entry.Value.FontFamily, entry.Value.Size * percent / 100f,
                                entry.Value.Style, entry.Value.Unit);
                            scaledFonts.Add((entry.Value, percent), font);
                        }
                        entry.Key.Font = font;
                    }
                }
                finally { ResumeLayout(); }
            };
            Disposed += (s, e) =>
            {
                foreach (Font font in scaledFonts.Values) font.Dispose();
            };
        }

        internal bool TryBeginTask(UserControl owner)
        {
            if (_activeTask != null) return false;
            _activeTask = owner;
            foreach (UserControl view in _taskViews)
                if (view != owner) view.Enabled = false;
            return true;
        }

        internal void EndTask(UserControl owner)
        {
            if (_activeTask != owner) return;
            _activeTask = null;
            if (IsDisposed || Disposing) return;
            foreach (UserControl view in _taskViews)
                view.Enabled = true;
        }

        private TabPage CreatePage(string title, UserControl content, int contentHeight)
        {
            _taskViews.Add(content);
            // Keep scrolling within the content viewport; the TabPage itself does not scroll.
            content.AutoScroll = false;
            content.Dock = DockStyle.Fill;
            var viewport = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                AutoScrollMinSize = new Size(720, contentHeight)
            };
            viewport.Controls.Add(content);
            var page = new TabPage(title) { BackColor = Theme.Background, UseVisualStyleBackColor = false };
            page.Controls.Add(viewport);
            return page;
        }

    }
}
