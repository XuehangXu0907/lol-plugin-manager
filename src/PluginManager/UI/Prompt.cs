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
            Form form = DialogShell.Create(owned);
            TableLayoutPanel layout = DialogShell.Layout();
            layout.Controls.Add(DialogShell.Message("prompt-message", message));
            FlowLayoutPanel buttons = DialogShell.ButtonRow();
            var action = DialogShell.Button("prompt-action", actionText, DialogResult.OK, ButtonKind.Primary, new Padding(0));
            var cancel = DialogShell.Button("prompt-cancel", Strings.Get("cancel"), DialogResult.Cancel, ButtonKind.Plain, Pad(8, 0, 0, 0));
            buttons.Controls.Add(action);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons);
            form.Controls.Add(layout);
            form.AcceptButton = action;
            form.CancelButton = cancel;
            return form;
        }
    }
}
