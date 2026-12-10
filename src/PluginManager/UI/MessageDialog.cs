using System.Drawing;
using System.Windows.Forms;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    public enum MessageKind
    {
        Info,
        /// <summary>Something failed: the message gets a gold "!" mark.</summary>
        Warning
    }

    /// <summary>The theme's message box: OK, or Yes/No where Esc and closing mean No.</summary>
    public static class MessageDialog
    {
        public static void Show(IWin32Window owner, string text, MessageKind kind)
        {
            using (Form form = Build(text, kind, confirm: false, owned: owner != null))
                form.ShowDialog(owner);
        }

        public static bool Confirm(IWin32Window owner, string text)
        {
            using (Form form = Build(text, MessageKind.Info, confirm: true, owned: owner != null))
                return form.ShowDialog(owner) == DialogResult.Yes;
        }

        // Built after any scale pass, so every size goes through UiScale.
        internal static Form Build(string text, MessageKind kind, bool confirm, bool owned)
        {
            Form form = DialogShell.Create(owned);
            var layout = DialogShell.Layout();
            layout.ColumnCount = 2;
            if (kind == MessageKind.Warning)
            {
                layout.Controls.Add(new Emblem
                {
                    Name = "dialog-mark",
                    Kind = EmblemKind.Initials,
                    Initials = "!",
                    Size = PxSize(36, 36),
                    Margin = Pad(0, 0, 14, 12),
                    Anchor = AnchorStyles.Top | AnchorStyles.Left
                }, 0, 0);
            }
            layout.Controls.Add(DialogShell.Message("dialog-message", text), 1, 0);

            FlowLayoutPanel buttons = DialogShell.ButtonRow();
            if (confirm)
            {
                var yes = DialogShell.Button("dialog-yes", Strings.Get("yes"), DialogResult.Yes, ButtonKind.Primary, new Padding(0));
                var no = DialogShell.Button("dialog-no", Strings.Get("no"), DialogResult.No, ButtonKind.Plain, Pad(8, 0, 0, 0));
                buttons.Controls.Add(yes);
                buttons.Controls.Add(no);
                form.AcceptButton = yes;
                form.CancelButton = no;
            }
            else
            {
                var ok = DialogShell.Button("dialog-ok", Strings.Get("ok"), DialogResult.OK, ButtonKind.Primary, new Padding(0));
                buttons.Controls.Add(ok);
                form.AcceptButton = ok;
                form.CancelButton = ok;
            }
            layout.Controls.Add(buttons, 0, 1);
            layout.SetColumnSpan(buttons, 2);
            form.Controls.Add(layout);
            return form;
        }
    }

    /// <summary>The pieces every themed dialog shares: window, message text, buttons.</summary>
    internal static class DialogShell
    {
        public static Form Create(bool owned)
        {
            var font = new Font(Strings.Lang == "zh" ? "Microsoft YaHei UI" : "Segoe UI", MainForm.TextSize);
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
                Padding = Pad(18, 16, 18, 14),
                Font = font,
                BackColor = Theme.Panel,
                ForeColor = Theme.Text
            };
            form.HandleCreated += (s, e) => TitleBar.Apply(form.Handle);
            form.Disposed += (s, e) => font.Dispose();
            return form;
        }

        public static TableLayoutPanel Layout()
        {
            return new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill, Margin = new Padding(0) };
        }

        public static Label Message(string name, string text)
        {
            return new Label
            {
                Name = name,
                Text = text,
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = Theme.Text,
                MaximumSize = new Size(Px(420), 0),
                Margin = Pad(0, 4, 0, 16)
            };
        }

        public static FlowLayoutPanel ButtonRow()
        {
            return new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0)
            };
        }

        public static ThemedButton Button(string name, string text, DialogResult result, ButtonKind kind, Padding margin)
        {
            return new ThemedButton
            {
                Name = name,
                Text = text,
                Kind = kind,
                MinimumSize = PxSize(90, 30),
                DialogResult = result,
                Margin = margin
            };
        }
    }
}
