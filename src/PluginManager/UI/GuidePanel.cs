using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using PluginManager.App;
using PluginManager.Model;
using PluginManager.Pengu;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    public enum GuideAction { Next, Back, Skip, InstallPengu, EnablePengu, InstallSelected, Finish, OpenApp }

    /// <summary>
    /// The first-run guide, shown in place of the main content: a stepper, the current step in a card, and a bar with
    /// Skip, Back and the step's main button. It only shows state and raises actions; the window runs them.
    /// Built after the window's scale pass, so every size goes through UiScale.
    /// </summary>
    public class GuidePanel : TableLayoutPanel
    {
        private static readonly GuideStep[] Steps = { GuideStep.Welcome, GuideStep.Choose, GuideStep.Pengu, GuideStep.Install, GuideStep.Done };

        private readonly FlowLayoutPanel _stepper = new FlowLayoutPanel();
        private readonly StepChip[] _chips = new StepChip[Steps.Length];
        private readonly ScrollList _scroll = new ScrollList();
        private readonly Card _card = new Card();
        private readonly Label _title = new Label();
        private readonly Label _body = new Label();
        private readonly Label _status = new Label();
        private readonly TableLayoutPanel _extra = new TableLayoutPanel();
        private readonly ThemedButton _skip = new ThemedButton();
        private readonly ThemedButton _back = new ThemedButton();
        private readonly ThemedButton _continue = new ThemedButton();
        private readonly ThemedButton _next = new ThemedButton();

        // Key → ticked, for every app and plugin that could be ticked when it first showed: its default (apps without
        // Pengu Loader, plugins with it), then the friend's own choice. Reloads and later Pengu Loader changes keep it.
        private readonly Dictionary<string, bool> _ticks = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        // Controls in the bold font, set again when the font changes.
        private readonly List<Control> _bold = new List<Control>();
        // Tick boxes on the Choose step. Never filtered on Enabled: that is false whenever the window is disabled, and
        // the guide is rendered while the window reloads.
        private readonly List<ThemedCheckBox> _choices = new List<ThemedCheckBox>();
        // Labels that wrap at the card's width, with how far they are indented inside it.
        private readonly List<KeyValuePair<Label, int>> _wrapping = new List<KeyValuePair<Label, int>>();

        private ToggleSwitch _autoUpdate;
        private Label _clientCheck;
        private LinkLabel _openLog;
        private bool _autoUpdateValue = true;
        private Font _titleFont;
        private Font _boldFont;
        private float _fontsFor;
        private bool _rendering;
        private bool _working;
        private string _statusText = string.Empty;
        private Color _statusColor = Theme.Text;
        private ViewState _state;
        private GuideStep _step;
        // The Pengu Loader step was shown: it stays among the steps (marked done once on) while a plugin is in play.
        private bool _penguShown;

        public event Action<GuideAction> ActionRequested;

        /// <summary>The friend changed an app's Start-with-Windows switch on the last step: the app id and on/off.</summary>
        public event Action<string, bool> AppStartWithWindowsChanged;

        /// <summary>The friend changed the automatic-update switch on the last step.</summary>
        public event Action<bool> AutoUpdateChanged;

        /// <summary>What the step's main button does.</summary>
        public GuideAction NextAction { get; private set; }

        /// <summary>App or plugin key → error text of the last install attempt; shown under it on the Install step.</summary>
        public IDictionary<string, string> InstallErrors { get; set; } = new Dictionary<string, string>();

        /// <summary>The app id of the last OpenApp action.</summary>
        public string ActionKey { get; private set; }

        /// <summary>Why the last Pengu Loader install or switch-on from step 2 failed; shown there until it is on.</summary>
        public string PenguError { get; set; }

        /// <summary>The ticked apps and plugins, apps first; they stay selected once installed.</summary>
        public IList<string> SelectedKeys
        {
            get
            {
                var keys = new List<string>();
                if (_state == null) return keys;
                foreach (AppRow row in _state.AppRows)
                    if (IsTicked(row.Key)) keys.Add(row.Key);
                foreach (PluginRow row in _state.CatalogRows)
                    if (IsTicked(row.Key)) keys.Add(row.Key);
                return keys;
            }
        }

        /// <summary>The Pengu Loader step is among the steps: a plugin is chosen or installed and Pengu Loader is missing
        /// or off, or its step was already shown.</summary>
        public bool PenguNeeded
        {
            get
            {
                if (_state == null) return false;
                if (Guide.PenguNeeded(_state, SelectedKeys)) return true;
                return _penguShown && _state.CatalogRows.Any(r => r.Installed != null || IsTicked(r.Key));
            }
        }

        public bool AutoUpdate
        {
            get { return _autoUpdate != null ? _autoUpdate.Checked : _autoUpdateValue; }
        }

        public GuidePanel()
        {
            SuspendLayout();
            Name = "guide";
            Dock = DockStyle.Fill;
            BackColor = Color.Transparent;
            Margin = new Padding(0);
            Padding = new Padding(0);
            ColumnCount = 1;
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            RowCount = 3;
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _stepper.Name = "guide-steps";
            _stepper.AutoSize = true;
            _stepper.WrapContents = true;
            _stepper.Dock = DockStyle.Fill;
            _stepper.BackColor = Color.Transparent;
            _stepper.Margin = Pad(20, 0, 20, 12);
            _stepper.SuspendLayout();
            for (int i = 0; i < _chips.Length; i++)
            {
                string id = Steps[i].ToString().ToLowerInvariant();
                _chips[i] = new StepChip
                {
                    Name = "guide-step-" + id,
                    Number = i + 1,
                    Text = Strings.Get("guide.step." + id),
                    Last = i == _chips.Length - 1,
                    Margin = Pad(0, 0, 8, 4)
                };
                _stepper.Controls.Add(_chips[i]);
            }
            _stepper.ResumeLayout(false);

            _scroll.Name = "guide-scroll";
            _scroll.Dock = DockStyle.Fill;
            _scroll.FlowDirection = FlowDirection.TopDown;
            _scroll.WrapContents = false;
            _scroll.AutoScroll = true;
            _scroll.BackColor = Theme.WindowMid;
            // As the plugin list: a smaller right margin, the card leaves room for a scroll bar.
            _scroll.Margin = Pad(20, 0, 4, 0);
            _scroll.SizeChanged += (s, e) => ApplyWidth();

            _card.AutoSize = true;
            _card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _card.ColumnCount = 1;
            _card.Edge = Theme.Gold;
            _card.Padding = Pad(22, 16, 20, 18);
            _card.Margin = Pad(0, 0, 0, 10);

            _title.Name = "guide-title";
            _title.AutoSize = true;
            _title.UseMnemonic = false;
            _title.ForeColor = Theme.GoldLight;
            _title.Margin = Pad(0, 0, 0, 10);

            _body.Name = "guide-body";
            _body.AutoSize = true;
            _body.UseMnemonic = false;
            _body.ForeColor = Theme.Text;
            _body.Margin = Pad(0, 0, 0, 10);

            _status.Name = "guide-status";
            _status.AutoSize = true;
            _status.UseMnemonic = false;
            _status.Margin = Pad(0, 2, 0, 8);

            _extra.Name = "guide-extra";
            _extra.AutoSize = true;
            _extra.ColumnCount = 1;
            _extra.Margin = new Padding(0);
            _extra.Padding = new Padding(0);

            _card.Controls.Add(_title);
            _card.Controls.Add(_body);
            _card.Controls.Add(_status);
            _card.Controls.Add(_extra);
            _scroll.Controls.Add(_card);
            _wrapping.Add(new KeyValuePair<Label, int>(_title, 0));
            _wrapping.Add(new KeyValuePair<Label, int>(_body, 0));
            _wrapping.Add(new KeyValuePair<Label, int>(_status, 0));

            Controls.Add(_stepper, 0, 0);
            Controls.Add(_scroll, 0, 1);
            Controls.Add(BuildBar(), 0, 2);
            ResumeLayout(false);
        }

        private Control BuildBar()
        {
            var bar = new FooterBar
            {
                Name = "guide-bar",
                AutoSize = true,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = Pad(20, 10, 20, 10)
            };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            Setup(_skip, "guide-skip", Strings.Get("guide.skip"), ButtonKind.Plain, new Padding(0));
            _skip.Anchor = AnchorStyles.Left;
            _skip.Click += (s, e) => Raise(GuideAction.Skip);

            Setup(_back, "guide-back", Strings.Get("guide.back"), ButtonKind.Plain, Pad(8, 0, 0, 0));
            _back.Click += (s, e) => Raise(GuideAction.Back);
            Setup(_continue, "guide-continue", Strings.Get("guide.next"), ButtonKind.Plain, Pad(8, 0, 0, 0));
            _continue.Visible = false;
            _continue.Click += (s, e) => Raise(GuideAction.Next);
            Setup(_next, "guide-next", Strings.Get("guide.start"), ButtonKind.Primary, Pad(8, 0, 0, 0));
            _next.MinimumSize = PxSize(110, 32);
            _next.Click += (s, e) => Raise(NextAction);

            var right = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0),
                BackColor = Color.Transparent
            };
            right.Controls.Add(_back);
            right.Controls.Add(_continue);
            right.Controls.Add(_next);
            bar.Controls.Add(_skip, 0, 0);
            bar.Controls.Add(right, 1, 0);
            return bar;
        }

        private static void Setup(ThemedButton button, string name, string text, ButtonKind kind, Padding margin)
        {
            button.Name = name;
            button.Text = text;
            button.Kind = kind;
            button.MinimumSize = PxSize(84, 32);
            button.Margin = margin;
        }

        private void Raise(GuideAction action)
        {
            Action<GuideAction> handler = ActionRequested;
            if (handler != null) handler(action);
        }

        // ---- Rendering ----

        public void Render(ViewState state, GuideStep step, ClientLoadState client)
        {
            _rendering = true;
            SuspendLayout();
            try
            {
                EnsureFonts();
                _state = state;
                _step = step;
                RecordDefaultTicks(state);
                if (step == GuideStep.Pengu) _penguShown = true;
                UpdateChips();

                _extra.SuspendLayout();
                _bold.Clear();
                _choices.Clear();
                _autoUpdate = null;
                _clientCheck = null;
                _openLog = null;
                _wrapping.RemoveRange(3, _wrapping.Count - 3);
                ControlCleanup.ClearAndDispose(_extra.Controls);
                _extra.RowStyles.Clear();
                _continue.Visible = false;
                _next.Enabled = true;
                SetStatus(string.Empty, Theme.Text);

                switch (step)
                {
                    case GuideStep.Welcome:
                        Show("guide.welcome.title", "guide.welcome.body");
                        SetNext("guide.start", GuideAction.Next);
                        break;
                    case GuideStep.Pengu:
                        RenderPengu(state);
                        break;
                    case GuideStep.Choose:
                        RenderChoose(state);
                        break;
                    case GuideStep.Install:
                        RenderInstall(state);
                        break;
                    default:
                        RenderDone(state, client);
                        break;
                }
                _back.Visible = step != GuideStep.Welcome;
                _extra.ResumeLayout();
                ApplyWidth();
            }
            finally
            {
                ResumeLayout();
                _rendering = false;
            }
        }

        /// <summary>While an action runs, the step says so (the whole window is disabled meanwhile).</summary>
        public void SetWorking(bool working)
        {
            _working = working;
            ShowStatus();
        }

        private void Show(string title, string body)
        {
            _title.Text = Strings.Get(title);
            _body.Text = Strings.Get(body);
        }

        private void SetNext(string text, GuideAction action)
        {
            _next.Text = Strings.Get(text);
            NextAction = action;
        }

        private void SetStatus(string text, Color color)
        {
            _statusText = text;
            _statusColor = color;
            ShowStatus();
        }

        private void ShowStatus()
        {
            string text = _working ? Strings.Get("guide.working") : _statusText;
            _status.Text = text;
            _status.ForeColor = _working ? Theme.Muted : _statusColor;
            _status.Visible = text.Length > 0;
        }

        private void RenderPengu(ViewState state)
        {
            Show("guide.pengu.title", "guide.pengu.body");
            bool failed = !string.IsNullOrEmpty(PenguError);
            if (state.Pengu == null)
            {
                if (failed) SetStatus(PenguError, Theme.Error);
                SetNext("guide.install.pengu", GuideAction.InstallPengu);
            }
            else if (!state.Pengu.Activated)
            {
                if (failed) SetStatus(PenguError, Theme.Error);
                else SetStatus(Strings.Get("guide.pengu.off"), Theme.Text);
                SetNext("guide.enable.pengu", GuideAction.EnablePengu);
            }
            else
            {
                SetStatus(Strings.Get("guide.pengu.ready"), Theme.Teal);
                SetNext("guide.next", GuideAction.Next);
            }
        }

        // ---- Choices ----

        private bool IsTicked(string key)
        {
            bool on;
            return key != null && _ticks.TryGetValue(key, out on) && on;
        }

        private static bool Tickable(AppRow row)
        {
            return row.State == AppState.NotInstalled;
        }

        private static bool Tickable(PluginRow row)
        {
            return row.Key != null && row.Installed == null && row.Latest != null;
        }

        // An item's default is decided once, when it can first be ticked.
        private void RecordDefaultTicks(ViewState state)
        {
            foreach (AppRow row in state.AppRows)
                if (Tickable(row) && !_ticks.ContainsKey(row.Key)) _ticks[row.Key] = state.Pengu == null;
            foreach (PluginRow row in state.CatalogRows)
                if (Tickable(row) && !_ticks.ContainsKey(row.Key)) _ticks[row.Key] = state.Pengu != null;
        }

        private static bool IsInstalled(ViewState state, string key)
        {
            AppRow app = FindApp(state, key);
            if (app != null) return app.Installed != null;
            PluginRow plugin = FindPlugin(state, key);
            return plugin != null && plugin.Installed != null;
        }

        private static AppRow FindApp(ViewState state, string key)
        {
            return state.AppRows.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        private static PluginRow FindPlugin(ViewState state, string key)
        {
            return state.CatalogRows.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        // Chips: the Pengu Loader one only while its step is among the steps, numbers follow the visible ones.
        private void UpdateChips()
        {
            if (_state == null) return;
            bool pengu = PenguNeeded || _step == GuideStep.Pengu;
            bool penguOn = _state.Pengu != null && _state.Pengu.Activated;
            bool anyInstalled = _state.AppRows.Any(r => r.Installed != null) || _state.CatalogRows.Any(r => r.Installed != null);
            bool installDone = anyInstalled && SelectedKeys.All(k => IsInstalled(_state, k));
            int number = 0;
            for (int i = 0; i < _chips.Length; i++)
            {
                GuideStep chipStep = Steps[i];
                StepChip chip = _chips[i];
                chip.Visible = chipStep != GuideStep.Pengu || pengu;
                if (chip.Visible) chip.Number = ++number;
                chip.Current = chipStep == _step;
                chip.Done = chipStep < _step || (chipStep == GuideStep.Pengu && penguOn) || (chipStep == GuideStep.Install && installDone);
            }
        }

        private void RenderChoose(ViewState state)
        {
            Show("guide.choose.title", "guide.choose.body");
            SetNext("guide.next", GuideAction.Next);
            foreach (AppRow row in state.AppRows)
                _extra.Controls.Add(ItemLine("guide-choice:", row.Key, row.DisplayName(Strings.Lang), row.Entry.DescriptionFor(Strings.Lang),
                    Tickable(row), row.Installed == null ? null : Strings.Format("guide.plugin.installed", row.Installed.Version ?? string.Empty), true));
            foreach (PluginRow row in state.CatalogRows)
                _extra.Controls.Add(ItemLine("guide-choice:", row.Key, row.DisplayName(Strings.Lang),
                    row.Entry == null ? string.Empty : row.Entry.DescriptionFor(Strings.Lang),
                    Tickable(row), row.Installed == null ? null : Strings.Format("guide.plugin.installed", row.Installed.Version), true));
            UpdateChooseNext();
        }

        // Next needs a choice, unless there is nothing left to choose.
        private void UpdateChooseNext()
        {
            if (_step != GuideStep.Choose) return;
            _next.Enabled = _choices.Count == 0 || SelectedKeys.Count > 0;
        }

        private void RenderInstall(ViewState state)
        {
            Show("guide.install.title", "guide.install.body");
            bool missing = false;
            foreach (string key in SelectedKeys)
            {
                AppRow app = FindApp(state, key);
                PluginRow plugin = app == null ? FindPlugin(state, key) : null;
                string name = app != null ? app.DisplayName(Strings.Lang) : plugin.DisplayName(Strings.Lang);
                string version = app != null ? (app.Installed == null ? null : app.Installed.Version ?? string.Empty)
                    : (plugin.Installed == null ? null : plugin.Installed.Version);
                string error;
                string result;
                bool ok = version != null;
                if (ok) result = Strings.Format("guide.plugin.installed", version);
                else
                {
                    missing = true;
                    result = InstallErrors != null && InstallErrors.TryGetValue(key, out error) ? Strings.Format("guide.plugin.failed", error) : null;
                }
                _extra.Controls.Add(ItemLine("guide-item:", key, name, null, false, result, ok));
            }

            if (!missing)
            {
                SetNext("guide.next", GuideAction.Next);
                return;
            }
            SetNext("guide.install.selected", GuideAction.InstallSelected);
            // After a failed install the friend may retry, or go on and retry later from the main window.
            _continue.Visible = InstallErrors != null && InstallErrors.Count > 0;
        }

        // One app or plugin: emblem, its name (a tick box when it can be ticked), description and a result line.
        private Control ItemLine(string prefix, string key, string name, string description, bool tickable, string result, bool ok)
        {
            var line = new TableLayoutPanel
            {
                AutoSize = true,
                ColumnCount = 2,
                Margin = Pad(0, 4, 0, 8),
                Padding = new Padding(0)
            };
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var emblem = new Emblem
            {
                Kind = Emblem.KindFor(key),
                Initials = Emblem.InitialsOf(name),
                Size = PxSize(36, 36),
                Margin = Pad(0, 0, 12, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            line.Controls.Add(emblem, 0, 0);
            line.SetRowSpan(emblem, 3);

            Control title;
            if (tickable)
            {
                var box = new ThemedCheckBox
                {
                    Name = prefix + key,
                    Text = name,
                    Tag = key,
                    Font = _boldFont,
                    Checked = IsTicked(key),
                    Margin = new Padding(0)
                };
                box.CheckedChanged += (s, e) => OnTicked(box);
                _choices.Add(box);
                title = box;
            }
            else
            {
                title = new Label { Name = prefix + key, Text = name, AutoSize = true, UseMnemonic = false, Font = _boldFont, ForeColor = Theme.Text, Margin = Pad(0, 2, 0, 0) };
            }
            _bold.Add(title);
            line.Controls.Add(title, 1, 0);

            int indent = emblem.Width + emblem.Margin.Horizontal;
            if (!string.IsNullOrEmpty(description))
            {
                var text = new Label { Text = description, AutoSize = true, UseMnemonic = false, ForeColor = Theme.Muted, Margin = Pad(0, 2, 0, 0) };
                line.Controls.Add(text, 1, 1);
                _wrapping.Add(new KeyValuePair<Label, int>(text, indent));
            }

            if (result != null)
            {
                var label = new Label
                {
                    Name = "guide-result:" + key,
                    Text = result,
                    AutoSize = true,
                    UseMnemonic = false,
                    ForeColor = ok ? Theme.Teal : Theme.Error,
                    Margin = Pad(0, 4, 0, 0)
                };
                line.Controls.Add(label, 1, 2);
                _wrapping.Add(new KeyValuePair<Label, int>(label, indent));
            }
            return line;
        }

        private void OnTicked(ThemedCheckBox box)
        {
            if (_rendering) return;
            _ticks[(string)box.Tag] = box.Checked;
            UpdateChips();
            UpdateChooseNext();
        }

        private void RenderDone(ViewState state, ClientLoadState client)
        {
            bool pluginInstalled = state.CatalogRows.Any(r => r.Installed != null);
            bool appInstalled = state.AppRows.Any(r => r.Installed != null);
            Show("guide.done.title", appInstalled && !pluginInstalled ? "guide.done.body.apps" : "guide.done.body");
            SetNext("guide.finish", GuideAction.Finish);
            foreach (AppRow row in state.AppRows)
                if (row.Installed != null) _extra.Controls.Add(AppLine(row));

            _autoUpdateValue = state.AutoUpdate;
            _autoUpdate = new ToggleSwitch
            {
                Name = "guide-auto-update",
                Text = Strings.Get("auto.update"),
                Checked = state.AutoUpdate,
                Enabled = state.AutoUpdateAvailable,
                Margin = Pad(0, 4, 0, 10)
            };
            ToggleSwitch toggle = _autoUpdate;
            toggle.CheckedChanged += (s, e) =>
            {
                _autoUpdateValue = toggle.Checked;
                if (_rendering) return;
                Action<bool> handler = AutoUpdateChanged;
                if (handler != null) handler(toggle.Checked);
            };
            _extra.Controls.Add(toggle);

            // The League client check is about Pengu Loader and plugins only.
            if (!pluginInstalled) return;
            _clientCheck = new Label
            {
                Name = "guide-client-check",
                AutoSize = true,
                UseMnemonic = false,
                Margin = Pad(0, 2, 0, 0)
            };
            _extra.Controls.Add(_clientCheck);
            _wrapping.Add(new KeyValuePair<Label, int>(_clientCheck, 0));

            _openLog = new LinkLabel
            {
                Name = "guide-open-log",
                Text = Strings.Get("open.log"),
                AutoSize = true,
                Margin = Pad(0, 4, 0, 0)
            };
            Theme.StyleLink(_openLog);
            _openLog.LinkClicked += (s, e) => Relaunch.OpenFolder(Settings.DataDir());
            _extra.Controls.Add(_openLog);
            SetClientState(client);
        }

        // An installed app on the last step: a sentence, Open and its Start-with-Windows switch.
        private Control AppLine(AppRow row)
        {
            string key = row.Key;
            string name = row.DisplayName(Strings.Lang);
            var line = new TableLayoutPanel
            {
                Name = "guide-app:" + key,
                AutoSize = true,
                ColumnCount = 2,
                Margin = Pad(0, 0, 0, 12),
                Padding = new Padding(0)
            };
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var emblem = new Emblem
            {
                Kind = Emblem.KindFor(key),
                Initials = Emblem.InitialsOf(name),
                Size = PxSize(36, 36),
                Margin = Pad(0, 0, 12, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            line.Controls.Add(emblem, 0, 0);
            line.SetRowSpan(emblem, 2);

            var text = new Label { Text = Strings.Format("guide.done.app", name), AutoSize = true, UseMnemonic = false, ForeColor = Theme.Text, Margin = Pad(0, 2, 0, 6) };
            line.Controls.Add(text, 1, 0);
            _wrapping.Add(new KeyValuePair<Label, int>(text, emblem.Width + emblem.Margin.Horizontal));

            // No transparent back colour: the switch fills itself with the colour it inherits.
            var controls = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            if (row.CanOpen)
            {
                var open = new ThemedButton { Name = "guide-open:" + key, Text = Strings.Get("app.open"), Kind = ButtonKind.Plain, MinimumSize = PxSize(72, 30), Margin = Pad(0, 0, 12, 0) };
                open.Click += (s, e) =>
                {
                    ActionKey = key;
                    Raise(GuideAction.OpenApp);
                };
                controls.Controls.Add(open);
            }
            else if (row.Installed.Running)
            {
                controls.Controls.Add(new Label { Text = Strings.Get("app.running"), AutoSize = true, UseMnemonic = false, ForeColor = Theme.Teal, Margin = Pad(0, 6, 12, 0) });
            }
            var autostart = new ToggleSwitch
            {
                Name = "guide-autostart:" + key,
                Text = Strings.Get("app.autostart"),
                Checked = row.Installed.StartWithWindows,
                Margin = Pad(0, 4, 0, 0)
            };
            autostart.CheckedChanged += (s, e) =>
            {
                if (_rendering) return;
                Action<string, bool> handler = AppStartWithWindowsChanged;
                if (handler != null) handler(key, autostart.Checked);
            };
            controls.Controls.Add(autostart);
            line.Controls.Add(controls, 1, 1);
            return line;
        }

        /// <summary>The last step's line about the League client; a link to the log folder when Pengu Loader did not load.</summary>
        public void SetClientState(ClientLoadState client)
        {
            if (_clientCheck == null) return;
            string key;
            Color color;
            switch (client)
            {
                case ClientLoadState.Loaded: key = "client.loaded"; color = Theme.Teal; break;
                case ClientLoadState.NotLoaded: key = "client.notloaded"; color = Theme.Error; break;
                case ClientLoadState.Unknown: key = "client.unknown"; color = Theme.Muted; break;
                default: key = "client.notrunning"; color = Theme.Muted; break;
            }
            _clientCheck.Text = Strings.Get(key);
            _clientCheck.ForeColor = color;
            _openLog.Visible = client == ClientLoadState.NotLoaded;
        }

        // ---- Sizes ----

        private void EnsureFonts()
        {
            if (_titleFont != null && _fontsFor == Font.Size) return;
            DisposeFonts();
            _fontsFor = Font.Size;
            _titleFont = new Font(Font.FontFamily, Font.Size + 4, FontStyle.Bold);
            _boldFont = new Font(Font, FontStyle.Bold);
            _title.Font = _titleFont;
            foreach (Control c in _bold) c.Font = _boldFont;
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_titleFont != null) EnsureFonts();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            EnsureFonts();
        }

        // The card fills the scrolling area's width less a scroll bar, so a long step scrolls only vertically.
        // Sizes are only assigned when they change: each assignment lays the panel out again.
        private void ApplyWidth()
        {
            int width = Math.Max(Px(240), _scroll.Width - SystemInformation.VerticalScrollBarWidth);
            var fixedWidth = new Size(width, 0);
            if (_card.MinimumSize != fixedWidth) _card.MinimumSize = fixedWidth;
            if (_card.MaximumSize != fixedWidth) _card.MaximumSize = fixedWidth;
            if (_card.Width != width) _card.Width = width;
            int inner = width - _card.Padding.Horizontal;
            foreach (KeyValuePair<Label, int> wrap in _wrapping)
            {
                var max = new Size(Math.Max(Px(120), inner - wrap.Value), 0);
                if (wrap.Key.MaximumSize != max) wrap.Key.MaximumSize = max;
            }
        }

        private void DisposeFonts()
        {
            if (_titleFont != null) _titleFont.Dispose();
            if (_boldFont != null) _boldFont.Dispose();
            _titleFont = null;
            _boldFont = null;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) DisposeFonts();
        }
    }
}
