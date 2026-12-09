using System;
using System.Drawing;
using System.Windows.Forms;
using PluginManager.Pengu;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>The Pengu Loader block at the top: status and folder when found, otherwise the install call to action.</summary>
    public class PenguPanel : TableLayoutPanel
    {
        private static readonly Color OnColor = Color.FromArgb(0x2E, 0x8B, 0x57);

        private Font _bold;
        private Font _large;

        public event Action InstallRequested;
        public event Action ToggleRequested;
        public event Action<string> FolderChosen;

        public PenguPanel()
        {
            AutoSize = true;
            ColumnCount = 1;
            // A fixed 100% column, so long text wraps instead of widening the panel past the window.
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            Margin = new Padding(0);
            Padding = new Padding(0, 0, 0, 8);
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

        /// <summary>Rebuilds the panel for a Pengu Loader install, or for "not found" when info is null.</summary>
        public void Render(PenguInfo info)
        {
            SuspendLayout();
            ControlCleanup.ClearAndDispose(Controls);
            if (_bold != null) _bold.Dispose();
            if (_large != null) _large.Dispose();
            _bold = new Font(Font, FontStyle.Bold);
            _large = new Font(Font.FontFamily, Font.Size + 2, FontStyle.Bold);
            RowStyles.Clear();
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
                Margin = Pad(0, 6, 12, 0)
            };
            var status = new Label
            {
                Name = "pengu-status",
                Text = Strings.Get(info.Activated ? "pengu.active" : "pengu.inactive"),
                AutoSize = true,
                ForeColor = info.Activated ? OnColor : SystemColors.GrayText,
                Margin = Pad(0, 6, 0, 0)
            };
            var toggle = MakeButton("pengu-toggle", Strings.Get(info.Activated ? "pengu.disable" : "pengu.enable"));
            toggle.Click += (s, e) => { if (ToggleRequested != null) ToggleRequested(); };
            statusLine.Controls.Add(label, 0, 0);
            statusLine.Controls.Add(status, 1, 0);
            statusLine.Controls.Add(toggle, 3, 0);

            var folderLine = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill, Margin = Pad(0, 4, 0, 0) };
            folderLine.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            folderLine.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var folder = new Label
            {
                Name = "pengu-folder",
                Text = info.Dir,
                UseMnemonic = false,
                AutoEllipsis = true,
                ForeColor = SystemColors.GrayText,
                Dock = DockStyle.Fill,
                Height = Px(28),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0)
            };
            var change = MakeButton("pengu-change", Strings.Get("pengu.change"));
            change.Click += (s, e) => PickFolder();
            folderLine.Controls.Add(folder, 0, 0);
            folderLine.Controls.Add(change, 1, 0);

            Controls.Add(statusLine);
            Controls.Add(folderLine);
        }

        private void RenderMissing()
        {
            var install = new Button
            {
                Name = "pengu-install",
                Text = Strings.Get("pengu.install"),
                AutoSize = true,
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
                ForeColor = SystemColors.GrayText,
                // Left and right: the text wraps at the window width.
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
            pick.LinkClicked += (s, e) => PickFolder();
            Controls.Add(install);
            Controls.Add(note);
            Controls.Add(pick);
        }

        private static Button MakeButton(string name, string text)
        {
            return new Button
            {
                Name = name,
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = PxSize(72, 28),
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
