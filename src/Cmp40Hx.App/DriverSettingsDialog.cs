using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Cmp40Hx.Core;

namespace Cmp40Hx.App
{
    internal sealed class DriverSettingsDialog : Form
    {
        private readonly ConfigStore _store;
        private readonly TextBox _work;
        private readonly TextBox _game;

        public DriverSettingsDialog(ConfigStore store)
        {
            _store = store;
            AppConfig config = store.Load();
            Text = "Thiết lập thư mục driver CMP 40HX";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.Sizable;
            AutoScrollMinSize = new Size(744, 420);
            AutoScroll = true;
            ClientSize = AutoScrollMinSize;
            MinimizeBox = ShowInTaskbar = false;
            Font = Theme.Base;
            BackColor = Theme.Background;

            Place(new Label { Text = "Chọn THƯ MỤC chứa bộ driver đã giải nén (có thể là thư mục cha của Display.Driver). "
                + "Công cụ sẽ tự tìm INF Display hỗ trợ CMP 40HX. Bấm Lưu không cài driver." }, 20, 14, 710, 48);
            _work = AddFolderRow("GPU công suất tối đa:", "tác vụ AI / làm việc", config.WorkDirectory,
                config.WorkInf, config.WorkVersion, 72);
            _game = AddFolderRow("GPU chơi game:", "chơi game", config.GameDirectory, config.GameInf, config.GameVersion, 144);
            Place(new Label { ForeColor = Theme.Muted,
                Text = "Nếu có nhiều INF cùng khớp, công cụ sẽ không tự chọn. Work và Game phải dùng hai phiên bản driver khác nhau." },
                20, 240, 710, 76);

            var save = Theme.FlatButton("Lưu", Theme.Blue);
            var cancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel };
            Place(save, 540, 351, 90, 32);
            Place(cancel, 640, 351, 90, 32);
            save.Click += (s, e) => SaveProfiles();
            AcceptButton = save;
            CancelButton = cancel;
            Theme.Apply(this);
        }

        private TextBox AddFolderRow(string title, string purpose, string folder, string inf, string version, int y)
        {
            Place(new Label { Text = title }, 20, y + 2, 150, 24);
            var path = new TextBox { Text = folder, AccessibleName = title };
            Place(path, 170, y, 480, 24);
            var preview = new Label { ForeColor = Theme.Muted, AutoEllipsis = true, Text =
                string.IsNullOrWhiteSpace(inf) ? "Chưa tìm INF" : "INF đã lưu: " + Path.GetFileName(inf) + " - " + version };
            Place(preview, 170, y + 31, 560, 36);
            path.TextChanged += (s, e) => preview.Text = "Chưa kiểm tra thư mục mới.";

            var browse = new Button { Text = "Chọn...", AccessibleName = "Chọn thư mục driver " + purpose };
            Place(browse, 660, y - 2, 70, 28);
            browse.Click += (s, e) =>
            {
                using (var picker = new FolderBrowserDialog
                {
                    Description = "Chọn THƯ MỤC driver " + purpose,
                    SelectedPath = Directory.Exists(path.Text) ? path.Text : Program.Paths.Root,
                    ShowNewFolderButton = false
                })
                {
                    if (picker.ShowDialog(this) != DialogResult.OK) return;
                    path.Text = picker.SelectedPath;
                }
                try
                {
                    var match = DriverFolderResolver.Resolve(path.Text);
                    preview.Text = "Tìm thấy: " + Path.GetFileName(match.InfPath) + " - DriverVer " + match.Version;
                }
                catch (Exception ex) { preview.Text = "Không hợp lệ: " + ex.Message; }
            };
            return path;
        }

        private void SaveProfiles()
        {
            try
            {
                var work = DriverFolderResolver.Resolve(_work.Text);
                var game = DriverFolderResolver.Resolve(_game.Text);
                if (DriverVersions.AreSame(work.Version, game.Version))
                    throw new InvalidOperationException("Hai INF có cùng DriverVer. Chọn hai phiên bản driver khác nhau.");

                AppConfig config = _store.Load();
                config.WorkDirectory = work.Folder;
                config.WorkInf = work.InfPath;
                config.GameDirectory = game.Folder;
                config.GameInf = game.InfPath;
                config.GameModel = string.Empty;
                _store.Save(config);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "CMP 40HX - Không thể lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Place(Control control, int x, int y, int width, int height)
        {
            control.SetBounds(x, y, width, height);
            Controls.Add(control);
        }
    }
}
