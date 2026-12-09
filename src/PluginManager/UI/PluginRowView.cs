using System;
using System.Drawing;
using System.Windows.Forms;
using PluginManager.Model;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>One plugin line: name, description, version text and only the buttons its row allows.</summary>
    public class PluginRowView : TableLayoutPanel
    {
        private readonly Label _description;
        private readonly FlowLayoutPanel _buttons;

        /// <summary>Raised with the action (install, update, toggle, remove) and the row.</summary>
        public event Action<string, PluginRow> ActionRequested;

        public PluginRowView(PluginRow row, Font nameFont)
        {
            Row = row;
            AutoSize = true;
            ColumnCount = 2;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Padding = Pad(0, 8, 0, 8);
            Margin = new Padding(0);

            var text = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0),
                Dock = DockStyle.Fill
            };
            var name = new Label
            {
                Text = row.DisplayName(Strings.Lang),
                AutoSize = true,
                UseMnemonic = false,
                Font = nameFont,
                Margin = Pad(0, 0, 0, 2)
            };
            text.Controls.Add(name);

            string description = row.Entry == null ? string.Empty : row.Entry.DescriptionFor(Strings.Lang);
            _description = new Label { Text = description, AutoSize = true, UseMnemonic = false, ForeColor = SystemColors.GrayText, Margin = Pad(0, 0, 0, 2) };
            if (description.Length > 0) text.Controls.Add(_description);

            string version = VersionText(row);
            if (version.Length > 0)
                text.Controls.Add(new Label { Text = version, AutoSize = true, UseMnemonic = false, Margin = new Padding(0) });

            _buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Margin = Pad(12, 0, 0, 0),
                Anchor = AnchorStyles.Right
            };
            if (row.CanInstall) AddButton("install", Strings.Get("plugin.install"));
            if (row.CanUpdate) AddButton("update", Strings.Get("plugin.update"));
            if (row.CanToggle)
                AddButton("toggle", Strings.Get(row.Installed != null && row.Installed.Enabled ? "plugin.disable" : "plugin.enable"));
            if (row.CanRemove) AddButton("remove", Strings.Get("plugin.remove"));

            Controls.Add(text, 0, 0);
            Controls.Add(_buttons, 1, 0);
        }

        public PluginRow Row { get; }

        /// <summary>Sets the row width and lets the description wrap inside what the buttons leave free.</summary>
        public void ApplyWidth(int width)
        {
            // Exactly the list's width: an auto-sized row would otherwise shrink to its content.
            MinimumSize = new Size(width, 0);
            MaximumSize = new Size(width, 0);
            Width = width;
            int free = width - Padding.Horizontal - _buttons.PreferredSize.Width - _buttons.Margin.Horizontal;
            _description.MaximumSize = new Size(Math.Max(Px(120), free), 0);
        }

        public static string VersionText(PluginRow row)
        {
            string text;
            switch (row.State)
            {
                case RowState.Current:
                    // Only plugins outside the catalog are "current" without a version: show nothing for them.
                    text = string.IsNullOrEmpty(row.Installed.Version) ? string.Empty : Strings.Format("plugin.current", row.Installed.Version);
                    break;
                case RowState.Outdated:
                    // No readable VERSION counts as outdated; say so instead of " → 1.4.0".
                    string installed = string.IsNullOrEmpty(row.Installed.Version) ? Strings.Get("plugin.unknown") : row.Installed.Version;
                    text = Strings.Format("plugin.outdated", installed, row.Latest.Version);
                    break;
                case RowState.Linked:
                    text = Strings.Get("plugin.linked");
                    break;
                case RowState.Unknown:
                    text = Strings.Get("plugin.unknown");
                    break;
                default:
                    text = string.Empty;
                    break;
            }
            if (row.Installed != null && !row.Installed.Enabled && !row.Installed.Linked)
                text = text.Length == 0 ? Strings.Get("plugin.off") : text + " · " + Strings.Get("plugin.off");
            return text;
        }

        private void AddButton(string action, string text)
        {
            var button = new Button
            {
                Name = action + ":" + Row.Key,
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = PxSize(72, 28),
                Margin = Pad(6, 0, 0, 0)
            };
            button.Click += (s, e) => { if (ActionRequested != null) ActionRequested(action, Row); };
            _buttons.Controls.Add(button);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // A thin separator line under the row.
            using (var pen = new Pen(SystemColors.ControlLight))
                e.Graphics.DrawLine(pen, 0, Height - 1, Width, Height - 1);
        }
    }
}
