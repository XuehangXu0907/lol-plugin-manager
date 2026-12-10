using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PluginManager.Model;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>One plugin card: emblem, name, description, version chips and only the buttons its row allows.</summary>
    public class PluginRowView : Card
    {
        private readonly Emblem _emblem;
        private readonly Label _description;
        private readonly FlowLayoutPanel _buttons;

        /// <summary>Raised with the action (install, update, toggle, remove) and the row.</summary>
        public event Action<string, PluginRow> ActionRequested;

        public PluginRowView(PluginRow row, Font nameFont, bool dimmed = false)
        {
            Row = row;
            AutoSize = true;
            ColumnCount = 3;
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Margin = Pad(0, 0, 0, 8);
            if (dimmed) Edge = Theme.Border;

            string name = row.DisplayName(Strings.Lang);
            _emblem = new Emblem
            {
                Kind = Emblem.KindFor(row.Key),
                Initials = Emblem.InitialsOf(name),
                Size = PxSize(40, 40),
                Margin = Pad(0, 2, 12, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            var text = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                Margin = new Padding(0),
                Dock = DockStyle.Fill
            };
            text.Controls.Add(new Label
            {
                Text = name,
                AutoSize = true,
                UseMnemonic = false,
                Font = nameFont,
                ForeColor = dimmed ? Theme.CaptionText : Theme.Text,
                Margin = Pad(0, 0, 0, 2)
            });

            string description = row.Entry == null ? string.Empty : row.Entry.DescriptionFor(Strings.Lang);
            _description = new Label { Text = description, AutoSize = true, UseMnemonic = false, ForeColor = Theme.Muted, Margin = Pad(0, 0, 0, 4) };
            if (description.Length > 0) text.Controls.Add(_description);

            IList<(string Text, bool IsNew)> chips = VersionChips(row);
            if (chips.Count > 0)
            {
                var chipLine = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, WrapContents = true, AutoSize = true, Margin = new Padding(0) };
                foreach (var chip in chips)
                    chipLine.Controls.Add(new Pill { Text = chip.Text, Accent = chip.IsNew ? Theme.Teal : Theme.Muted, Outlined = chip.IsNew });
                text.Controls.Add(chipLine);
            }
            // Screen readers get the version as one sentence.
            AccessibleDescription = VersionText(row);

            _buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Margin = Pad(12, 0, 0, 0),
                Anchor = AnchorStyles.Right
            };
            if (row.CanInstall) AddButton("install", Strings.Get("plugin.install"), ButtonKind.Primary);
            if (row.CanUpdate) AddButton("update", Strings.Get("plugin.update"), ButtonKind.Primary);
            if (row.CanToggle)
                AddButton("toggle", Strings.Get(row.Installed != null && row.Installed.Enabled ? "plugin.disable" : "plugin.enable"), ButtonKind.Plain);
            if (row.CanRemove) AddButton("remove", Strings.Get("plugin.remove"), ButtonKind.Plain);

            Controls.Add(_emblem, 0, 0);
            Controls.Add(text, 1, 0);
            Controls.Add(_buttons, 2, 0);
        }

        public PluginRow Row { get; }

        /// <summary>Sets the card width and lets the description wrap inside what the emblem and buttons leave free.</summary>
        public void ApplyWidth(int width)
        {
            // Exactly the list's width: an auto-sized card would otherwise shrink to its content.
            MinimumSize = new Size(width, 0);
            MaximumSize = new Size(width, 0);
            Width = width;
            int free = width - Padding.Horizontal - _emblem.Width - _emblem.Margin.Horizontal
                - _buttons.PreferredSize.Width - _buttons.Margin.Horizontal;
            _description.MaximumSize = new Size(Math.Max(Px(120), free), 0);
        }

        /// <summary>The chips under the description: the installed version, a new version (IsNew) and on/off.</summary>
        public static IList<(string Text, bool IsNew)> VersionChips(PluginRow row)
        {
            var chips = new List<(string Text, bool IsNew)>();
            switch (row.State)
            {
                case RowState.Current:
                    // Only plugins outside the catalog are "current" without a version: no chip for them.
                    if (!string.IsNullOrEmpty(row.Installed.Version)) chips.Add((Strings.Format("plugin.current", row.Installed.Version), false));
                    break;
                case RowState.Outdated:
                    chips.Add((string.IsNullOrEmpty(row.Installed.Version)
                        ? Strings.Get("plugin.unknown")
                        : Strings.Format("plugin.installed.chip", row.Installed.Version), false));
                    chips.Add((Strings.Format("plugin.new.chip", row.Latest.Version), true));
                    break;
                case RowState.Linked:
                    chips.Add((Strings.Get("plugin.linked"), false));
                    break;
                case RowState.Unknown:
                    chips.Add((Strings.Get("plugin.unknown"), false));
                    break;
            }
            if (row.Installed != null && !row.Installed.Enabled && !row.Installed.Linked)
                chips.Add((Strings.Get("plugin.off"), false));
            return chips;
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

        private void AddButton(string action, string text, ButtonKind kind)
        {
            var button = new ThemedButton
            {
                Name = action + ":" + Row.Key,
                Text = text,
                Kind = kind,
                MinimumSize = PxSize(72, 30),
                Margin = Pad(6, 0, 0, 0)
            };
            button.Click += (s, e) => { if (ActionRequested != null) ActionRequested(action, Row); };
            _buttons.Controls.Add(button);
        }
    }
}
