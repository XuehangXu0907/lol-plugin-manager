using System.Drawing;
using System.Windows.Forms;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>A small message box with one labelled action button and Cancel; Esc and closing the window cancel.</summary>
    public static class Prompt
    {
        public static bool Ask(IWin32Window owner, string message, string actionText)
        {
            using (Form form = Build(message, actionText, owner != null))
                return form.ShowDialog(owner) == DialogResult.OK;
        }

        // Built after any scale pass, so every size goes through UiScale.
        internal static Form Build(string message, string actionText, bool owned)
        {
            var form = new Form
            {
                Text = Strings.Get("title"),
                Icon = AppIcon.Shared,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = owned ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = !owned,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = Pad(12, 12, 12, 12),
                Font = SystemFonts.MessageBoxFont
            };

            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill };
            var label = new Label
            {
                Name = "prompt-message",
                Text = message,
                AutoSize = true,
                UseMnemonic = false,
                MaximumSize = new Size(Px(420), 0),
                Margin = Pad(0, 0, 0, 12)
            };
            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0)
            };
            var action = MakeButton("prompt-action", actionText, DialogResult.OK, new Padding(0));
            var cancel = MakeButton("prompt-cancel", Strings.Get("cancel"), DialogResult.Cancel, Pad(8, 0, 0, 0));
            buttons.Controls.Add(action);
            buttons.Controls.Add(cancel);

            layout.Controls.Add(label);
            layout.Controls.Add(buttons);
            form.Controls.Add(layout);
            form.AcceptButton = action;
            form.CancelButton = cancel;
            return form;
        }

        private static Button MakeButton(string name, string text, DialogResult result, Padding margin)
        {
            return new Button
            {
                Name = name,
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = PxSize(90, 28),
                DialogResult = result,
                Margin = margin
            };
        }
    }
}
