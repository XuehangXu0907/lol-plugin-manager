using System.Drawing;
using System.Windows.Forms;

namespace PluginManager.UI
{
    /// <summary>A small message box with one labelled action button; closing the window declines.</summary>
    public static class Prompt
    {
        public static bool Ask(IWin32Window owner, string message, string actionText)
        {
            using (var form = new Form())
            {
                form.Text = Strings.Get("title");
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.StartPosition = owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
                form.MinimizeBox = false;
                form.MaximizeBox = false;
                form.ShowInTaskbar = owner == null;
                form.AutoSize = true;
                form.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                form.Padding = new Padding(12);
                form.Font = SystemFonts.MessageBoxFont;

                var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
                var label = new Label
                {
                    Text = message,
                    AutoSize = true,
                    MaximumSize = new Size(420, 0),
                    Margin = new Padding(0, 0, 0, 12)
                };
                var button = new Button
                {
                    Name = "prompt-action",
                    Text = actionText,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    MinimumSize = new Size(90, 28),
                    DialogResult = DialogResult.OK,
                    Anchor = AnchorStyles.Right,
                    Margin = new Padding(0)
                };
                layout.Controls.Add(label);
                layout.Controls.Add(button);
                form.Controls.Add(layout);
                form.AcceptButton = button;
                return form.ShowDialog(owner) == DialogResult.OK;
            }
        }
    }
}
