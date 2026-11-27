using System.Windows.Forms;

namespace Cmp40Hx.App
{
    /// <summary>Small layout helpers kept from the first legacy-style window. The Unlocker tab now lives in <see cref="UnlockerTab"/>.</summary>
    internal static class LegacyTabLayout
    {
        public static Button AddButton(Control parent, string text, int x, int y, int width, int height)
        {
            Button button = Theme.FlatButton(text, Theme.Blue);
            button.Enabled = false;
            Add(parent, button, x, y, width, height);
            return button;
        }

        private static void Add(Control parent, Control child, int x, int y, int width, int height)
        {
            child.SetBounds(x, y, width, height);
            parent.Controls.Add(child);
        }
    }
}
