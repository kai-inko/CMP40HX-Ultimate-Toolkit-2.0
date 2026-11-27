using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Cmp40Hx.App
{
    /// <summary>Colors, fonts and small control factories shared by all tabs.</summary>
    internal static class Theme
    {
        public static readonly Color Navy = Color.FromArgb(28, 43, 64);
        public static readonly Color Blue = Color.FromArgb(88, 226, 255);
        public static readonly Color Green = Color.FromArgb(107, 242, 177);
        public static readonly Color Orange = Color.FromArgb(255, 197, 94);
        public static readonly Color Surface = Color.FromArgb(40, 54, 73);
        public static readonly Color Background = Color.FromArgb(22, 30, 43);
        public static readonly Color Muted = Color.FromArgb(186, 202, 221);
        public static readonly Color Danger = Color.FromArgb(255, 147, 166);
        public static readonly Color Text = Color.FromArgb(241, 247, 255);
        public static readonly Color Border = Color.FromArgb(88, 115, 145);
        private static readonly Color Input = Color.FromArgb(16, 25, 38);
        private static readonly Color SelectedTab = Color.FromArgb(24, 67, 88);
        private static readonly Color Action = Color.FromArgb(29, 83, 162);
        private static readonly Color SecondaryAction = Color.FromArgb(53, 67, 90);
        private static readonly Color SuccessAction = Color.FromArgb(27, 79, 60);
        private static readonly Color WarningAction = Color.FromArgb(91, 60, 23);
        private static readonly Color DangerAction = Color.FromArgb(105, 35, 48);

        public static Font Base = new Font("Segoe UI", 9F);
        public static Font Title = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
        public static Font Mono = new Font("Consolas", 8.5F);

        public static Button FlatButton(string text, Color back)
        {
            var button = new Button
            {
                Text = text,
                Font = Base
            };
            StyleButton(button, back);
            return button;
        }

        private static void StyleButton(Button button, Color intent)
        {
            // Preserve intent when Apply revisits a button created by the factory.
            bool warning = intent == Orange || intent == WarningAction;
            bool danger = intent == Danger || intent == DangerAction || intent.R > intent.B + 50;
            bool success = intent == Green || intent == SuccessAction;
            button.BackColor = warning ? WarningAction : danger ? DangerAction
                : success ? SuccessAction : intent == Navy || intent == SecondaryAction ? SecondaryAction : Action;
            button.ForeColor = warning ? Orange : danger ? Danger : success ? Green : Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = button.BackColor == Action
                ? Color.FromArgb(100, 164, 251) : ControlPaint.Light(button.BackColor, 0.18F);
            button.FlatAppearance.MouseOverBackColor = button.BackColor == Action
                ? Color.FromArgb(34, 101, 185) : ControlPaint.Light(button.BackColor, 0.14F);
            button.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(button.BackColor, 0.1F);
            button.Cursor = Cursors.Hand;
        }

        public static GroupBox Group(string text)
        {
            return new DarkGroupBox { Text = text, Font = Base, ForeColor = Text, BackColor = Surface };
        }

        public static TextBox LogBox()
        {
            return new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = Mono,
                BackColor = Input,
                ForeColor = Text,
                BorderStyle = BorderStyle.FixedSingle
            };
        }

        /// <summary>Apply once after construction, including controls not created by the factories.</summary>
        internal static void Apply(Control root)
        {
            if (root is Button button)
            {
                StyleButton(button, button.BackColor);
            }
            else if (root is TextBoxBase || root is ListBox || root is ComboBox || root is NumericUpDown)
            {
                root.BackColor = Input;
                root.ForeColor = Text;
                if (root is TextBoxBase textBox) textBox.BorderStyle = BorderStyle.FixedSingle;
                if (root is ListBox list) list.BorderStyle = BorderStyle.FixedSingle;
                if (root is ComboBox combo) combo.FlatStyle = FlatStyle.Flat;
                if (root is NumericUpDown number) number.BorderStyle = BorderStyle.FixedSingle;
            }
            else if (root is Label)
            {
                if (root is LinkLabel link)
                {
                    link.LinkColor = Blue;
                    link.ActiveLinkColor = Text;
                    link.VisitedLinkColor = Muted;
                }
                if (root.ForeColor != Muted && root.ForeColor != Green
                    && root.ForeColor != Orange && root.ForeColor != Danger)
                    root.ForeColor = Text;
                root.BackColor = Color.Transparent;
            }
            else
            {
                root.ForeColor = Text;
                root.BackColor = root is GroupBox ? Surface
                    : root.BackColor == Navy ? Navy
                    : root.Parent is GroupBox ? Surface : Background;
                if (root is CheckBox check) check.UseVisualStyleBackColor = false;
                if (root is RadioButton radio) radio.UseVisualStyleBackColor = false;
                if (root is TabPage page) page.UseVisualStyleBackColor = false;
            }

            if (root is TabControl tabs)
            {
                tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabs.DrawItem += DrawTab;
            }
            // Native scrollbars cannot be transparent. Ask Windows for dark tracks/thumbs;
            // retain standard scrolling and its OS fallback rather than hiding the controls.
            root.HandleCreated += ApplyNativeTheme;
            if (root.IsHandleCreated) ApplyNativeTheme(root, EventArgs.Empty);
            foreach (Control child in root.Controls) Apply(child);
        }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr handle, string subAppName, string subIdList);

        private static void ApplyNativeTheme(object sender, EventArgs e)
        {
            var control = (Control)sender;
            if (SystemInformation.HighContrast) return;
            // The dark Explorer theme is Windows-version dependent; older systems keep
            // their native chrome. This is a visual hint, not a transparency API.
            SetWindowTheme(control.Handle, "DarkMode_Explorer", null);
        }

        private static void DrawTab(object sender, DrawItemEventArgs e)
        {
            var tabs = (TabControl)sender;
            bool selected = tabs.SelectedIndex == e.Index;
            bool highContrast = SystemInformation.HighContrast;
            Color back = highContrast ? (selected ? SystemColors.Highlight : SystemColors.Control)
                : selected ? SelectedTab : Navy;
            Color fore = highContrast ? (selected ? SystemColors.HighlightText : SystemColors.ControlText)
                : selected ? Blue : Muted;
            using (var brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);
            if (selected && !highContrast)
                using (var brush = new SolidBrush(Blue))
                    e.Graphics.FillRectangle(brush, e.Bounds.Left, e.Bounds.Bottom - 3, e.Bounds.Width, 3);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font,
                e.Bounds, fore, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
                | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            if (selected && tabs.Focused)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(e.Bounds, -4, -4), fore, back);
        }
    }

    internal sealed class DarkGroupBox : GroupBox
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            Size caption = TextRenderer.MeasureText(Text, Font);
            using (var pen = new Pen(Theme.Border))
                e.Graphics.DrawLine(pen, 0, 0, Math.Max(0, Width - 1), 0);
            var bounds = new Rectangle(8, 2, Math.Max(0, Width - 16), caption.Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, bounds, ForeColor, BackColor,
                TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>The native TabControl ignores BackColor for its light page frame.</summary>
    internal sealed class DarkTabControl : TabControl
    {
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x000F || !IsHandleCreated || SystemInformation.HighContrast) return; // WM_PAINT
            Rectangle page = DisplayRectangle;
            // Paint only the native page frame, never the headers or page contents.
            using (Graphics graphics = Graphics.FromHwnd(Handle))
            {
                // Native painting also leaves a light strip beside the last tab.
                using (var chrome = new Region(ClientRectangle))
                {
                    chrome.Exclude(page);
                    for (int index = 0; index < TabCount; index++)
                        chrome.Exclude(GetTabRect(index));
                    using (var brush = new SolidBrush(Theme.Background))
                        graphics.FillRegion(brush, chrome);
                }
            }
        }
    }

    /// <summary>Preserves the ProgressBar API with a quiet track and blue progress.</summary>
    internal sealed class DarkProgressBar : ProgressBar
    {
        private readonly Timer _animation;
        private int _offset;

        public DarkProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            ForeColor = Theme.Blue;
            _animation = new Timer();
            _animation.Tick += (sender, args) =>
            {
                _offset = (_offset + 4) % Math.Max(1, ClientSize.Width);
                Invalidate();
            };
        }

        public new ProgressBarStyle Style
        {
            get => base.Style;
            set { base.Style = value; SyncAnimation(); Invalidate(); }
        }

        public new int MarqueeAnimationSpeed
        {
            get => base.MarqueeAnimationSpeed;
            set { base.MarqueeAnimationSpeed = value; SyncAnimation(); Invalidate(); }
        }

        private void SyncAnimation()
        {
            if (_animation == null) return;
            _animation.Interval = Math.Max(1, MarqueeAnimationSpeed);
            _animation.Enabled = Visible && IsHandleCreated
                && Style == ProgressBarStyle.Marquee && MarqueeAnimationSpeed > 0;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SyncAnimation();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_animation != null) _animation.Stop();
            base.OnHandleDestroyed(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            SyncAnimation();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Surface);
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            if (width <= 0 || height <= 0) return;
            using (var fill = new SolidBrush(Theme.Blue))
            {
                if (Style == ProgressBarStyle.Marquee)
                {
                    int block = Math.Max(1, width / 4);
                    e.Graphics.FillRectangle(fill, _offset, 0, block, height);
                    e.Graphics.FillRectangle(fill, _offset - width, 0, block, height);
                }
                else if (Maximum > Minimum)
                {
                    int filled = (int)((long)(Value - Minimum) * width / (Maximum - Minimum));
                    e.Graphics.FillRectangle(fill, 0, 0, filled, height);
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _animation?.Dispose();
            base.Dispose(disposing);
        }
    }
}
