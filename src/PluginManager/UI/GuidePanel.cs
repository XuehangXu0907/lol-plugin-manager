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
    public enum GuideAction { Next, Back, Skip, InstallPengu, EnablePengu, InstallSelected, Finish }

    /// <summary>
    /// The first-run guide, shown in place of the main content: a stepper, the current step in a card, and a bar with
    /// Skip, Back and the step's main button. It only shows state and raises actions; the window runs them.
    /// Built after the window's scale pass, so every size goes through UiScale.
    /// </summary>
    public class GuidePanel : TableLayoutPanel
    {
        private static readonly string[] StepNames = { "guide.step.welcome", "guide.step.pengu", "guide.step.plugins", "guide.step.done" };

        private readonly FlowLayoutPanel _stepper = new FlowLayoutPanel();
        private readonly StepChip[] _chips = new StepChip[4];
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

        // Plugin keys the friend unticked: a reload keeps their choice.
        private readonly HashSet<string> _unchecked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<ThemedCheckBox> _boxes = new List<ThemedCheckBox>();
        // Check boxes of plugins not installed yet. Never filtered on Enabled: that is false whenever the window is
        // disabled, and the guide is rendered while the window reloads.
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
        private bool _pluginStep;

        public event Action<GuideAction> ActionRequested;

        /// <summary>The friend changed the automatic-update switch on the last step.</summary>
        public event Action<bool> AutoUpdateChanged;

        /// <summary>What the step's main button does.</summary>
        public GuideAction NextAction { get; private set; }

        /// <summary>Plugin key → error text of the last install attempt; shown under each plugin on the plugins step.</summary>
        public IDictionary<string, string> PluginErrors { get; set; } = new Dictionary<string, string>();

        /// <summary>Why the last Pengu Loader install or switch-on from step 2 failed; shown there until it is on.</summary>
        public string PenguError { get; set; }

        /// <summary>Ticked plugins that are not installed yet.</summary>
        public IList<string> SelectedPluginKeys
        {
            get { return _choices.Where(b => b.Checked).Select(b => (string)b.Tag).ToList(); }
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
                _chips[i] = new StepChip
                {
                    Name = "guide-step-" + (i + 1),
                    Number = i + 1,
                    Text = Strings.Get(StepNames[i]),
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
                bool penguOn = state.Pengu != null && state.Pengu.Activated;
                bool pluginInstalled = state.CatalogRows.Any(r => r.Installed != null);
                for (int i = 0; i < _chips.Length; i++)
                {
                    _chips[i].Current = i == (int)step;
                    _chips[i].Done = i < (int)step || (i == 1 && penguOn) || (i == 2 && pluginInstalled);
                }

                _extra.SuspendLayout();
                _boxes.Clear();
                _choices.Clear();
                _autoUpdate = null;
                _clientCheck = null;
                _openLog = null;
                _wrapping.RemoveRange(3, _wrapping.Count - 3);
                ControlCleanup.ClearAndDispose(_extra.Controls);
                _extra.RowStyles.Clear();
                _pluginStep = step == GuideStep.Plugins;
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
                    case GuideStep.Plugins:
                        RenderPlugins(state);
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

        private void RenderPlugins(ViewState state)
        {
            Show("guide.plugins.title", "guide.plugins.body");
            bool missing = false;
            foreach (PluginRow row in state.CatalogRows)
            {
                if (row.Installed == null) missing = true;
                _extra.Controls.Add(PluginLine(row));
            }

            if (!missing)
            {
                SetNext("guide.next", GuideAction.Next);
                return;
            }
            SetNext("guide.install.selected", GuideAction.InstallSelected);
            _next.Enabled = SelectedPluginKeys.Count > 0;
            // After a failed install the friend may retry, or go on and retry later from the main window.
            _continue.Visible = PluginErrors != null && PluginErrors.Count > 0;
        }

        private Control PluginLine(PluginRow row)
        {
            string key = row.Key;
            string name = row.DisplayName(Strings.Lang);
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

            bool installed = row.Installed != null;
            var box = new ThemedCheckBox
            {
                Name = "guide-plugin:" + key,
                Text = name,
                Tag = key,
                Font = _boldFont,
                Checked = installed || !_unchecked.Contains(key),
                Enabled = !installed,
                Margin = new Padding(0)
            };
            _boxes.Add(box);
            if (!installed)
            {
                box.CheckedChanged += (s, e) => OnPluginTicked(box);
                _choices.Add(box);
            }
            line.Controls.Add(box, 1, 0);

            int indent = emblem.Width + emblem.Margin.Horizontal;
            string description = row.Entry == null ? string.Empty : row.Entry.DescriptionFor(Strings.Lang);
            if (!string.IsNullOrEmpty(description))
            {
                var text = new Label
                {
                    Text = description,
                    AutoSize = true,
                    UseMnemonic = false,
                    ForeColor = Theme.Muted,
                    Margin = Pad(0, 2, 0, 0)
                };
                line.Controls.Add(text, 1, 1);
                _wrapping.Add(new KeyValuePair<Label, int>(text, indent));
            }

            string error;
            string result = installed ? Strings.Format("guide.plugin.installed", row.Installed.Version)
                : PluginErrors != null && PluginErrors.TryGetValue(key, out error) ? Strings.Format("guide.plugin.failed", error) : null;
            if (result != null)
            {
                var label = new Label
                {
                    Name = "guide-result:" + key,
                    Text = result,
                    AutoSize = true,
                    UseMnemonic = false,
                    ForeColor = installed ? Theme.Teal : Theme.Error,
                    Margin = Pad(0, 4, 0, 0)
                };
                line.Controls.Add(label, 1, 2);
                _wrapping.Add(new KeyValuePair<Label, int>(label, indent));
            }
            return line;
        }

        private void OnPluginTicked(ThemedCheckBox box)
        {
            if (_rendering) return;
            var key = (string)box.Tag;
            if (box.Checked) _unchecked.Remove(key);
            else _unchecked.Add(key);
            if (NextAction == GuideAction.InstallSelected) _next.Enabled = SelectedPluginKeys.Count > 0;
        }

        private void RenderDone(ViewState state, ClientLoadState client)
        {
            Show("guide.done.title", "guide.done.body");
            SetNext("guide.finish", GuideAction.Finish);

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
            foreach (ThemedCheckBox box in _boxes) box.Font = _boldFont;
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
