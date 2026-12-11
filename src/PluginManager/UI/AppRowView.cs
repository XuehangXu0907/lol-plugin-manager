using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using PluginManager.Model;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>One app card, like a plugin card: emblem, name, description, version chips, the Start-with-Windows
    /// switch and only the buttons its row allows.</summary>
    public class AppRowView : Card
    {
        private readonly Emblem _emblem;
        private readonly Label _description;
        private readonly Label _note;
        private readonly FlowLayoutPanel _buttons;

        /// <summary>Raised with the action (install, update, open, remove, autostart-on, autostart-off) and the row.</summary>
        public event Action<string, AppRow> ActionRequested;

        public AppRowView(AppRow row, Font nameFont)
        {
            Row = row;
            Name = "app:" + row.Key;
            AutoSize = true;
            ColumnCount = 3;
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Margin = Pad(0, 0, 0, 8);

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
            text.Controls.Add(new Label { Text = name, AutoSize = true, UseMnemonic = false, Font = nameFont, ForeColor = Theme.Text, Margin = Pad(0, 0, 0, 2) });

            string description = row.Entry.DescriptionFor(Strings.Lang);
            _description = new Label { Text = description, AutoSize = true, UseMnemonic = false, ForeColor = Theme.Muted, Margin = Pad(0, 0, 0, 4) };
            if (description.Length > 0) text.Controls.Add(_description);

            // The chip line carries the version as one sentence for screen readers and UI automation.
            var chipLine = new FlowLayoutPanel
            {
                Name = "app-version:" + row.Key,
                AccessibleName = VersionText(row),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoSize = true,
                Margin = new Padding(0)
            };
            foreach (var chip in VersionChips(row))
                chipLine.Controls.Add(new Pill { Text = chip.Text, Accent = chip.IsNew ? Theme.Teal : Theme.Muted, Outlined = chip.IsNew });
            text.Controls.Add(chipLine);

            _note = new Label { Text = Strings.Get("app.nochecksum"), AutoSize = true, UseMnemonic = false, ForeColor = Theme.Muted, Margin = Pad(0, 4, 0, 0) };
            if (row.State == AppState.NoChecksum) text.Controls.Add(_note);

            if (row.CanSetStartWithWindows)
            {
                var autostart = new ToggleSwitch
                {
                    Name = "app-autostart:" + row.Key,
                    Text = Strings.Get("app.autostart"),
                    Checked = row.Installed != null && row.Installed.StartWithWindows,
                    Margin = Pad(0, 6, 0, 0)
                };
                autostart.CheckedChanged += (s, e) => Raise(autostart.Checked ? "autostart-on" : "autostart-off");
                text.Controls.Add(autostart);
            }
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
            if (row.CanOpen) AddButton("open", Strings.Get("app.open"), row.CanUpdate ? ButtonKind.Plain : ButtonKind.Primary);
            if (row.CanRemove) AddButton("remove", Strings.Get("plugin.remove"), ButtonKind.Plain);

            Controls.Add(_emblem, 0, 0);
            Controls.Add(text, 1, 0);
            Controls.Add(_buttons, 2, 0);
        }

        public AppRow Row { get; }

        /// <summary>Sets the card width and lets the texts wrap inside what the emblem and buttons leave free.</summary>
        public void ApplyWidth(int width)
        {
            MinimumSize = new Size(width, 0);
            MaximumSize = new Size(width, 0);
            Width = width;
            int free = width - Padding.Horizontal - _emblem.Width - _emblem.Margin.Horizontal
                - _buttons.PreferredSize.Width - _buttons.Margin.Horizontal;
            var max = new Size(Math.Max(Px(120), free), 0);
            _description.MaximumSize = max;
            _note.MaximumSize = max;
        }

        /// <summary>The chips under the description: versions, a new version (IsNew) and "Running".</summary>
        public static IList<(string Text, bool IsNew)> VersionChips(AppRow row)
        {
            var chips = new List<(string Text, bool IsNew)>();
            string installed = row.Installed == null ? null : row.Installed.Version;
            switch (row.State)
            {
                case AppState.Current:
                    chips.Add((Strings.Format("plugin.current", installed), false));
                    break;
                case AppState.Outdated:
                    chips.Add((Strings.Format("plugin.installed.chip", installed), false));
                    chips.Add((Strings.Format("plugin.new.chip", row.Latest.Version), true));
                    break;
                case AppState.VersionUnknown:
                    chips.Add((Strings.Get("plugin.unknown"), false));
                    chips.Add((Strings.Format("plugin.new.chip", row.Latest.Version), true));
                    break;
                case AppState.NoChecksum:
                case AppState.Unknown:
                    if (row.Installed != null)
                        chips.Add((installed == null ? Strings.Get("plugin.unknown") : Strings.Format("plugin.installed.chip", installed), false));
                    break;
            }
            if (row.Installed != null && row.Installed.Running) chips.Add((RunningText(row.Installed), false));
            return chips;
        }

        public static string VersionText(AppRow row)
        {
            string installed = row.Installed == null ? null : row.Installed.Version;
            string text;
            switch (row.State)
            {
                case AppState.Current:
                    text = Strings.Format("plugin.current", installed);
                    break;
                case AppState.Outdated:
                    text = Strings.Format("plugin.outdated", installed, row.Latest.Version);
                    break;
                case AppState.VersionUnknown:
                    text = Strings.Format("plugin.outdated", Strings.Get("plugin.unknown"), row.Latest.Version);
                    break;
                case AppState.NoChecksum:
                    text = Strings.Get("app.nochecksum");
                    break;
                case AppState.Unknown:
                    if (row.Installed == null) text = string.Empty;
                    else text = installed == null ? Strings.Get("plugin.unknown") : Strings.Format("plugin.installed.chip", installed);
                    break;
                default:
                    text = string.Empty;
                    break;
            }
            if (row.Installed != null && row.Installed.Running)
                text = text.Length == 0 ? RunningText(row.Installed) : text + " · " + RunningText(row.Installed);
            return text;
        }

        private static string RunningText(PluginManager.Apps.InstalledApp installed)
        {
            return Strings.Get(installed.RestartPending ? "app.running.old" : "app.running");
        }

        private void AddButton(string action, string text, ButtonKind kind)
        {
            var button = new ThemedButton
            {
                Name = "app-" + action + ":" + Row.Key,
                Text = text,
                Kind = kind,
                MinimumSize = PxSize(72, 30),
                Margin = Pad(6, 0, 0, 0)
            };
            button.Click += (s, e) => Raise(action);
            _buttons.Controls.Add(button);
        }

        private void Raise(string action)
        {
            if (ActionRequested != null) ActionRequested(action, Row);
        }
    }
}
