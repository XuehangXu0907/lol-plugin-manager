using System;
using System.Drawing;
using System.Windows.Forms;
using PluginManager.Pengu;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>The Pengu Loader card at the top: status and folder when found, otherwise the install call to action.</summary>
    public class PenguPanel : Card
    {
        private Font _bold;
        private Font _large;

        public event Action InstallRequested;
        public event Action ToggleRequested;
        public event Action<string> FolderChosen;

        public PenguPanel()
        {
            AutoSize = true;
            ColumnCount = 2;
            // The emblem, then a 100% column, so long text wraps instead of widening the card past the window.
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            Margin = new Padding(0, 0, 0, 8);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_bold != null) _bold.Dispose();
                if (_large != null) _large.Dispose();
            }
            base.Dispose(disposing);
        }

        /// <summary>Rebuilds the card for a Pengu Loader install, or for "not found" when info is null.</summary>
        public void Render(PenguInfo info)
        {
            SuspendLayout();
            ControlCleanup.ClearAndDispose(Controls);
            if (_bold != null) _bold.Dispose();
            if (_large != null) _large.Dispose();
            _bold = new Font(Font, FontStyle.Bold);
            _large = new Font(Font.FontFamily, Font.Size + 2, FontStyle.Bold);
            RowStyles.Clear();
            var emblem = new Emblem { Kind = EmblemKind.Pengu, Size = PxSize(44, 44), Margin = Pad(0, 2, 14, 0), Anchor = AnchorStyles.Top | AnchorStyles.Left };
            Controls.Add(emblem, 0, 0);
            if (info == null) RenderMissing();
            else RenderFound(info);
            ResumeLayout();
        }

        private void RenderFound(PenguInfo info)
        {
            var statusLine = new TableLayoutPanel { AutoSize = true, ColumnCount = 4, Dock = DockStyle.Fill, Margin = new Padding(0) };
            statusLine.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            statusLine.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            statusLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusLine.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var label = new Label
            {
                Name = "pengu-label",
                Text = Strings.Format("pengu.label", info.Version ?? string.Empty).TrimEnd(),
                AutoSize = true,
                Font = _bold,
                ForeColor = Theme.Text,
                Anchor = AnchorStyles.Left,
                Margin = Pad(0, 0, 10, 0)
            };
            var status = new Pill
            {
                Name = "pengu-status",
                Text = Strings.Get(info.Activated ? "pengu.active" : "pengu.inactive"),
                Accent = info.Activated ? Theme.Teal : Theme.Muted,
                Outlined = info.Activated,
                Anchor = AnchorStyles.Left
            };
            var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Right };
            // Turning it on is the step the friend needs; turning it off is not.
            var toggle = MakeButton("pengu-toggle", Strings.Get(info.Activated ? "pengu.disable" : "pengu.enable"),
                info.Activated ? ButtonKind.Plain : ButtonKind.Primary);
            toggle.Click += (s, e) => { if (ToggleRequested != null) ToggleRequested(); };
            var change = MakeButton("pengu-change", Strings.Get("pengu.change"), ButtonKind.Plain);
            change.Click += (s, e) => PickFolder();
            buttons.Controls.Add(toggle);
            buttons.Controls.Add(change);
            statusLine.Controls.Add(label, 0, 0);
            statusLine.Controls.Add(status, 1, 0);
            statusLine.Controls.Add(buttons, 3, 0);
            statusLine.SetRowSpan(buttons, 2);

            var folder = new Label
            {
                Name = "pengu-folder",
                Text = info.Dir,
                UseMnemonic = false,
                AutoEllipsis = true,
                ForeColor = Theme.Muted,
                Dock = DockStyle.Fill,
                Height = Theme.MeasureLine("Ag", Font).Height + Px(6),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Pad(0, 2, 0, 0)
            };
            statusLine.Controls.Add(folder, 0, 1);
            statusLine.SetColumnSpan(folder, 3);

            Controls.Add(statusLine, 1, 0);
        }

        private void RenderMissing()
        {
            var install = new ThemedButton
            {
                Name = "pengu-install",
                Text = Strings.Get("pengu.install"),
                Kind = ButtonKind.Primary,
                MinimumSize = new Size(0, Px(44)),
                Dock = DockStyle.Top,
                Font = _large,
                Margin = Pad(0, 0, 0, 6)
            };
            install.Click += (s, e) => { if (InstallRequested != null) InstallRequested(); };
            var note = new Label
            {
                Name = "pengu-install-note",
                Text = Strings.Get("pengu.install.note"),
                AutoSize = true,
                ForeColor = Theme.Muted,
                // Left and right: the text wraps at the card width.
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = Pad(0, 0, 0, 6)
            };
            var pick = new LinkLabel
            {
                Name = "pengu-pick",
                Text = Strings.Get("pengu.pick"),
                AutoSize = true,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0)
            };
            Theme.StyleLink(pick);
            pick.LinkClicked += (s, e) => PickFolder();
            Controls.Add(install, 1, 0);
            Controls.Add(note, 1, 1);
            Controls.Add(pick, 1, 2);
        }

        private static ThemedButton MakeButton(string name, string text, ButtonKind kind)
        {
            return new ThemedButton
            {
                Name = name,
                Text = text,
                Kind = kind,
                MinimumSize = PxSize(72, 30),
                Margin = Pad(6, 0, 0, 0)
            };
        }

        private void PickFolder()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                if (dialog.ShowDialog(FindForm()) == DialogResult.OK && FolderChosen != null)
                    FolderChosen(dialog.SelectedPath);
            }
        }
    }
}
