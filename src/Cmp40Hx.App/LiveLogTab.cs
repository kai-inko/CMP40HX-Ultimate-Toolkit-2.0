using System;
using System.Windows.Forms;

namespace Cmp40Hx.App
{
    internal sealed class LiveLogTab : TabPage
    {
        private const int HistoryLimit = 512 * 1024;
        private readonly TextBox _output = Theme.LogBox();

        public LiveLogTab() : base(Strings.LiveLogTitle)
        {
            Padding = new Padding(12);
            _output.AccessibleName = Strings.LiveLogTitle;
            _output.Dock = DockStyle.Fill;
            var toolbar = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(0, 0, 0, 8) };
            var clear = Theme.FlatButton(Strings.LiveLogClear, Theme.Orange);
            clear.Dock = DockStyle.Right;
            clear.Width = 136;
            clear.Click += (s, e) => _output.Clear();
            toolbar.Controls.Add(new Label
            {
                Text = Strings.LiveLogTitle, Font = Theme.Title,
                Dock = DockStyle.Fill, TextAlign = System.Drawing.ContentAlignment.MiddleLeft
            });
            toolbar.Controls.Add(clear);
            Controls.Add(_output);
            Controls.Add(toolbar);
        }

        // Producers already marshal background callbacks to the UI thread.
        public Action<string> ForSource(string source)
        {
            return text =>
            {
                if (IsDisposed) return;
                int start = _output.SelectionStart;
                int length = _output.SelectionLength;
                bool restoreSelection = _output.Focused && (length > 0 || start < _output.TextLength);
                _output.AppendText($"[{DateTime.Now:HH:mm:ss}] [{source}] {text}" + Environment.NewLine);

                int removed = 0;
                if (_output.TextLength > HistoryLimit)
                {
                    string history = _output.Text;
                    int cutoff = history.Length - (HistoryLimit * 3 / 4);
                    int newline = history.IndexOf('\n', cutoff);
                    removed = newline >= 0 && newline < history.Length - 1 ? newline + 1 : cutoff;
                    _output.Text = history.Substring(removed);
                }

                if (restoreSelection)
                {
                    int first = Math.Max(0, start - removed);
                    int last = Math.Max(first, start + length - removed);
                    _output.Select(first, last - first);
                    _output.ScrollToCaret();
                }
                else if (removed > 0)
                {
                    _output.Select(_output.TextLength, 0);
                    _output.ScrollToCaret();
                }
            };
        }
    }
}
