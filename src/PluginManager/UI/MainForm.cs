using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using PluginManager.App;
using PluginManager.Model;
using PluginManager.Pengu;
using static PluginManager.UI.UiScale;

namespace PluginManager.UI
{
    /// <summary>The window: lays out the ViewState and routes every button to the controller, one action at a time.</summary>
    public class MainForm : Form
    {
        private readonly Controller _controller;
        private readonly Options _options;

        private readonly TableLayoutPanel _root = new TableLayoutPanel();
        private readonly TableLayoutPanel _banner = new TableLayoutPanel();
        private readonly PenguPanel _pengu = new PenguPanel();
        private readonly ScrollList _list = new ScrollList();
        private readonly ThemedButton _updateAll = new ThemedButton();
        private readonly ToggleSwitch _autoUpdate = new ToggleSwitch();

        private Control _footer;
        private GuidePanel _guide;
        private GuideStep _guideStep;
        private bool _guideDecided;
        private ClientLoadState _clientState = ClientLoadState.NotRunning;
        // The last guide step looks at the League client every two seconds, one check at a time, on a pool thread.
        private readonly Timer _clientTimer = new Timer { Interval = 2000 };
        private bool _checkingClient;
        // Plugin key → error text of the guide's last install attempt.
        private readonly Dictionary<string, string> _guideErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // Why the guide's last Pengu Loader action failed: shown in step 2 (not in a dialog) until the step changes.
        private string _guidePenguError;
        private Font _bold;
        private Font _titleFont;
        private Image _iconImage;
        private ViewState _state;
        private bool _busy;
        private bool _closing;

        // Set while Render changes the switch, so that change is not taken as a click.
        private bool _rendering;

        // Set by an action: shown once the reload that follows it has finished.
        private Func<string> _afterReload;

        public MainForm(Controller controller, Options options) : this(controller, options, TextSize) { }

        /// <summary>The window's text size in points (9 pt read as small).</summary>
        internal const float TextSize = 10.5F;

        // fontSize lets layout tests render large text in a 96-DPI window.
        internal MainForm(Controller controller, Options options, float fontSize)
        {
            _controller = controller;
            _options = options;

            // Everything below is written in 96-DPI units. Layout stays suspended until the controls exist,
            // so the one scale pass on ResumeLayout converts all of them to this screen's DPI together.
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            // "Leagueforge 1.0.0": the product name alone stays the shortcut and dialog title.
            Text = Strings.Get("title") + " " + AppInfo.Version;
            Icon = AppIcon.Shared;
            Font = new Font(Strings.Lang == "zh" ? "Microsoft YaHei UI" : "Segoe UI", fontSize);
            _bold = new Font(Font, FontStyle.Bold);
            _titleFont = new Font(Font.FontFamily, fontSize + 7, FontStyle.Bold);
            ClientSize = new Size(860, 640);
            StartPosition = FormStartPosition.CenterScreen;
            Padding = new Padding(0);
            BackColor = Theme.WindowMid;
            ForeColor = Theme.Text;
            // The gradient is painted by the form; children with a transparent back colour show it through.
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            BuildLayout();
            ResumeLayout(false);
            PerformLayout();

            // Set after the scale pass, in device pixels.
            MinimumSize = SizeFromClientSize(PxSize(720, 560));
            FitToScreen(Screen.FromPoint(MousePosition).WorkingArea);

            CheckClient = controller == null ? (Func<ClientLoadState>)null : controller.CheckClient;
            _clientTimer.Tick += async (s, e) => await PollClientAsync();

            Shown += async (s, e) =>
            {
                if (_controller != null) await Task.Run(() => _controller.EnsureAutoStart());
                await ReloadAsync();
            };
        }

        // A large scale on a small screen (1366x768 at 125%) must not open the window taller than the screen.
        private void FitToScreen(Rectangle area)
        {
            if (area.Width <= 0 || area.Height <= 0) return;
            MinimumSize = new Size(Math.Min(MinimumSize.Width, area.Width), Math.Min(MinimumSize.Height, area.Height));
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        }

        private void BuildLayout()
        {
            _root.Name = "root";
            _root.Dock = DockStyle.Fill;
            _root.BackColor = Color.Transparent;
            _root.Margin = new Padding(0);
            _root.Padding = new Padding(0);
            _root.ColumnCount = 1;
            // A fixed 100% column: without it the column takes the widest child's preferred width (the one-line
            // footer) and every docked child is laid out wider than the window.
            _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _root.RowCount = 6;
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var rule = new GoldRule { Dock = DockStyle.Fill, Height = 1, Margin = new Padding(20, 10, 20, 14) };

            _banner.AutoSize = true;
            _banner.ColumnCount = 1;
            _banner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _banner.Dock = DockStyle.Fill;
            _banner.BackColor = Color.Transparent;
            _banner.Margin = new Padding(20, 0, 20, 4);

            _pengu.Dock = DockStyle.Fill;
            _pengu.Margin = new Padding(20, 0, 20, 10);
            _pengu.InstallRequested += () => Fire(InstallPenguAsync);
            _pengu.ToggleRequested += () => Fire(TogglePenguAsync);
            _pengu.FolderChosen += path => Fire(() => ChoosePenguFolderAsync(path));

            _list.Name = "plugin-list";
            _list.Dock = DockStyle.Fill;
            _list.FlowDirection = FlowDirection.TopDown;
            _list.WrapContents = false;
            _list.AutoScroll = true;
            _list.BackColor = Theme.WindowMid;
            // The right margin is smaller: the cards leave room for a scroll bar, and end in line with the Pengu card.
            _list.Margin = new Padding(20, 0, 4, 0);
            _list.SizeChanged += (s, e) => ApplyRowWidths();

            _root.Controls.Add(BuildHeader(), 0, 0);
            _root.Controls.Add(rule, 0, 1);
            _root.Controls.Add(_banner, 0, 2);
            _root.Controls.Add(_pengu, 0, 3);
            _root.Controls.Add(_list, 0, 4);
            _footer = BuildFooter();
            _root.Controls.Add(_footer, 0, 5);
            Controls.Add(_root);
        }

        private Control BuildHeader()
        {
            var header = new TableLayoutPanel
            {
                AutoSize = true,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Margin = new Padding(20, 14, 20, 0)
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            using (var large = new Icon(AppIcon.Shared, 64, 64)) _iconImage = large.ToBitmap();
            var icon = new PictureBox
            {
                Image = _iconImage,
                SizeMode = PictureBoxSizeMode.Zoom,
                Size = new Size(44, 44),
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 12, 0),
                Anchor = AnchorStyles.Left
            };
            var title = new Label
            {
                Name = "app-title",
                Text = Strings.Get("title"),
                AutoSize = true,
                UseMnemonic = false,
                Font = _titleFont,
                ForeColor = Theme.Gold,
                BackColor = Color.Transparent,
                Margin = new Padding(0)
            };
            var subtitle = new Label
            {
                Name = "app-subtitle",
                Text = Strings.Get("subtitle"),
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = Theme.Muted,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(1, 0, 0, 0)
            };
            header.Controls.Add(icon, 0, 0);
            header.SetRowSpan(icon, 2);
            header.Controls.Add(title, 1, 0);
            header.Controls.Add(subtitle, 1, 1);
            return header;
        }

        private Control BuildFooter()
        {
            var footer = new FooterBar
            {
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 2,
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                Padding = new Padding(20, 10, 20, 10)
            };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // Update all and the switch share a line, and the switch moves under the button when the line is too narrow.
            var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
            _updateAll.Name = "update-all";
            _updateAll.Text = Strings.Get("update.all");
            _updateAll.Kind = ButtonKind.Primary;
            _updateAll.MinimumSize = new Size(100, 30);
            _updateAll.Margin = new Padding(0, 0, 20, 0);
            _updateAll.Enabled = false;
            _updateAll.Click += (s, e) => Fire(() => _controller.UpdateAllAsync());

            _autoUpdate.Name = "auto-update";
            _autoUpdate.Text = Strings.Get("auto.update");
            _autoUpdate.Margin = new Padding(0, 4, 0, 0);
            _autoUpdate.Checked = true;
            _autoUpdate.Enabled = false;
            _autoUpdate.CheckedChanged += (s, e) =>
            {
                if (_rendering) return;
                bool on = _autoUpdate.Checked;
                Fire(() => Task.Run(() => _controller.SetAutoUpdate(on)), needsLock: false);
            };
            actions.Controls.Add(_updateAll);
            actions.Controls.Add(_autoUpdate);

            var log = new LinkLabel { Name = "open-log", Text = Strings.Get("open.log"), AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(12, 0, 0, 0) };
            Theme.StyleLink(log);
            log.LinkClicked += (s, e) => Relaunch.OpenFolder(Settings.DataDir());

            var note = new Label
            {
                Name = "restart-note",
                Text = Strings.Get("restart.note"),
                AutoSize = true,
                ForeColor = Theme.Muted,
                // Left and right: the text wraps at the footer width instead of widening it.
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0, 6, 0, 0)
            };
            footer.Controls.Add(actions, 0, 0);
            footer.Controls.Add(log, 1, 0);
            footer.Controls.Add(note, 0, 1);
            footer.SetColumnSpan(note, 2);
            return footer;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            TitleBar.Apply(Handle);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Theme.PaintWindow(e.Graphics, ClientRectangle, e.ClipRectangle);
        }

        // The gradient stretches with the window: everything that shows it through has to repaint.
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (IsHandleCreated) _root.Invalidate(true);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_bold != null) _bold.Dispose();
                if (_titleFont != null) _titleFont.Dispose();
                if (_iconImage != null) _iconImage.Dispose();
                _clientTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---- Rendering ----

        // What the Apps section showed at the last render (AppListModel.Signature).
        private string _shownApps;

        internal void Render(ViewState state)
        {
            _state = state;
            _shownApps = AppListModel.Signature(state.AppRows);
            // Nothing is drawn while the cards are rebuilt; one repaint at the end instead of a flicker per control.
            bool frozen = IsHandleCreated && _root.Visible;
            if (frozen) SendMessage(_root.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            try
            {
                SuspendLayout();
                RenderBanner(state);
                // The guide replaces the main content: the list is rebuilt when the guide ends.
                if (_guide != null)
                {
                    RenderGuide();
                    ResumeLayout();
                    return;
                }
                _pengu.Render(state.Pengu);

                _list.SuspendLayout();
                ControlCleanup.ClearAndDispose(_list.Controls);
                if (state.AppRows.Count > 0)
                {
                    _list.Controls.Add(new SectionHeader { Name = "apps-header", Text = Strings.Get("apps") + "  " + state.AppRows.Count });
                    foreach (AppRow app in state.AppRows) AddAppRow(app);
                }
                if (state.CatalogRows.Count > 0)
                {
                    // Without Pengu Loader the plugins cannot be installed yet; the header says why.
                    string plugins = Strings.Get("plugins") + "  " + state.CatalogRows.Count;
                    if (state.Pengu == null) plugins += "  ·  " + Strings.Get("plugins.needsPengu");
                    _list.Controls.Add(new SectionHeader { Name = "plugins-header", Text = plugins });
                }
                foreach (PluginRow row in state.CatalogRows) AddRow(row, false);
                if (state.OtherRows.Count > 0)
                {
                    _list.Controls.Add(new SectionHeader { Name = "others-header", Text = Strings.Get("others") + "  " + state.OtherRows.Count });
                    foreach (PluginRow row in state.OtherRows) AddRow(row, true);
                }
                _list.ResumeLayout();
                ApplyRowWidths();

                _updateAll.Enabled = PluginListModel.Updatable(state.CatalogRows.Concat(state.OtherRows)).Count > 0
                    || AppListModel.Updatable(state.AppRows).Count > 0;
                _rendering = true;
                _autoUpdate.Checked = state.AutoUpdate;
                _autoUpdate.Enabled = state.AutoUpdateAvailable;
                _rendering = false;
                ResumeLayout();
            }
            finally
            {
                if (frozen)
                {
                    SendMessage(_root.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
                    _root.Invalidate(true);
                }
            }
        }

        private const int WM_SETREDRAW = 0x000B;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

        // A failed load still leaves a usable window: the install panel and a retry line, never a blank list.
        internal void RenderLoadFailure()
        {
            _state = new ViewState { LoadFailed = true };
            Render(_state);
        }

        private void RenderBanner(ViewState state)
        {
            ControlCleanup.ClearAndDispose(_banner.Controls);
            _banner.RowStyles.Clear();
            if (state.ManagerUpdate != null)
                AddBanner(Strings.Format("self.update", state.ManagerUpdate.Version), Theme.Gold, "self-update", Strings.Get("self.update.button"),
                    ButtonKind.Primary, () => Fire(ApplySelfUpdateAsync));
            if (state.NewerCatalogSchema)
                AddBanner(Strings.Get("catalog.newer"), Theme.Teal, null, null, ButtonKind.Plain, null);
            if (state.LoadFailed)
                AddBanner(Strings.Get("load.failed"), Theme.Error, "retry", Strings.Get("retry"), ButtonKind.Plain, () => Fire(() => Task.FromResult(0)));
            else if (state.Offline)
                AddBanner(Strings.Get("offline"), Theme.Teal, "retry", Strings.Get("retry"), ButtonKind.Plain, () => Fire(() => Task.FromResult(0)));
            _banner.Visible = _banner.Controls.Count > 0;
        }

        private void AddBanner(string text, Color edge, string buttonName, string buttonText, ButtonKind kind, Action onClick)
        {
            var line = new Card
            {
                AutoSize = true,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Edge = edge,
                Padding = Pad(14, 8, 10, 8),
                Margin = Pad(0, 0, 0, 6)
            };
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            line.Controls.Add(new Label
            {
                Name = "banner-text",
                Text = text,
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = Theme.Text,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0)
            }, 0, 0);
            if (buttonName != null)
            {
                var button = new ThemedButton
                {
                    Name = buttonName,
                    Text = buttonText,
                    Kind = kind,
                    MinimumSize = PxSize(72, 30),
                    Margin = Pad(12, 0, 0, 0),
                    Anchor = AnchorStyles.Right
                };
                button.Click += (s, e) => onClick();
                line.Controls.Add(button, 1, 0);
            }
            _banner.Controls.Add(line);
        }

        private void AddRow(PluginRow row, bool dimmed)
        {
            var view = new PluginRowView(row, _bold, dimmed);
            view.ActionRequested += (action, r) => Fire(() => RunRowActionAsync(action, r));
            _list.Controls.Add(view);
        }

        private void AddAppRow(AppRow row)
        {
            var view = new AppRowView(row, _bold);
            // Opening an app or switching its start with Windows changes no installed files: no install lock.
            view.ActionRequested += (action, r) => Fire(() => RunAppActionAsync(action, r),
                needsLock: action == "install" || action == "update" || action == "remove");
            _list.Controls.Add(view);
        }

        // Cards always leave room for a scroll bar, so a long list never gets a horizontal one. Measured from the
        // list's outer width: its client width shrinks when the vertical bar appears, which would resize the cards.
        private void ApplyRowWidths()
        {
            int width = Math.Max(Px(200), _list.Width - SystemInformation.VerticalScrollBarWidth);
            foreach (Control c in _list.Controls)
            {
                var view = c as PluginRowView;
                if (view != null) view.ApplyWidth(width);
                var app = c as AppRowView;
                if (app != null) app.ApplyWidth(width);
                var header = c as SectionHeader;
                if (header != null) header.ApplyWidth(width);
            }
        }

        // ---- Running actions: one at a time, never overlapping ----

        private async void Fire(Func<Task> work, bool needsLock = true)
        {
            await RunAsync(work, needsLock);
        }

        private async Task RunAsync(Func<Task> work, bool needsLock = true)
        {
            if (_busy || _closing) return;
            // Plugin files change in one process at a time: the background mode holds this lock while it updates.
            // Taken and released here on the UI thread (a mutex belongs to its thread; await resumes on this one).
            InstallLock installLock = needsLock ? InstallLock.TryTake() : null;
            if (needsLock && installLock == null)
            {
                ShowMessage(Strings.Get("busy.background"), MessageKind.Info);
                return;
            }
            SetBusy(true);
            Exception error = null;
            try
            {
                await work();
            }
            catch (Exception ex)
            {
                error = ex;
                Log.Error("Action failed.", ex);
            }
            finally
            {
                if (installLock != null) installLock.Dispose();
            }
            if (_closing || IsDisposed) return;
            if (error != null) ShowError(error);
            if (_closing || IsDisposed) return;
            await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            SetBusy(true);
            try
            {
                _state = await _controller.LoadAsync();
                Render(_state);
                DecideGuide();
            }
            catch (Exception ex)
            {
                Log.Error("Loading failed.", ex);
                RenderLoadFailure();
                ShowError(ex);
            }
            finally
            {
                SetBusy(false);
            }

            Func<string> notice = _afterReload;
            _afterReload = null;
            string text = notice == null ? null : notice();
            if (!string.IsNullOrEmpty(text)) ShowMessage(text, MessageKind.Info);
        }

        internal void SetBusy(bool busy)
        {
            _busy = busy;
            _root.Enabled = !busy;
            UseWaitCursor = busy;
            if (_guide != null) _guide.SetWorking(busy);
        }

        // ---- First-run guide ----

        // Once, after the first load that worked: the guide shows while setup is incomplete and it was never skipped
        // or finished. Under test flags guideDone is neither read nor written (only --guide shows it there).
        private void DecideGuide()
        {
            if (_guideDecided || _state == null || _state.LoadFailed) return;
            _guideDecided = true;
            bool? done = _options.ForceGuide || _options.NoSelfInstall ? (bool?)null : _controller.GuideDone();
            if (Guide.ShouldShow(_state, done, _options)) StartGuide(Guide.FirstStep(_options));
            else if (Guide.ShouldMarkDone(_state, done, _options)) _controller.MarkGuideDone();
        }

        /// <summary>Shows the guide at a step in place of the Pengu Loader card, the plugin list and the footer.</summary>
        internal void StartGuide(GuideStep step)
        {
            _guideStep = step;
            if (_guide == null)
            {
                _root.SuspendLayout();
                _guide = new GuidePanel();
                _guide.ActionRequested += HandleGuideAction;
                _guide.AutoUpdateChanged += on =>
                {
                    if (_controller != null) Fire(() => Task.Run(() => _controller.SetAutoUpdate(on)), needsLock: false);
                };
                _guide.AppStartWithWindowsChanged += (key, on) =>
                {
                    AppRow row = FindAppRow(key);
                    if (_controller != null && row != null)
                        Fire(() => Task.Run(() => _controller.SetAppStartWithWindows(row, on)), needsLock: false);
                };
                _pengu.Visible = false;
                _footer.Visible = false;
                _root.Controls.Remove(_list);
                _root.Controls.Add(_guide, 0, 4);
                _root.ResumeLayout();
            }
            RenderGuide();
        }

        private void RenderGuide()
        {
            _guide.InstallErrors = _guideErrors;
            _guide.PenguError = _guidePenguError;
            _guide.Render(_state ?? new ViewState(), _guideStep, _clientState);
            UpdateClientTimer();
        }

        /// <summary>Reads whether the League client loaded Pengu Loader; the controller's check unless a test replaces it.</summary>
        internal Func<ClientLoadState> CheckClient { get; set; }

        internal bool ClientCheckRunning
        {
            get { return _clientTimer.Enabled; }
        }

        private void UpdateClientTimer()
        {
            // Only plugins load through Pengu Loader: with none installed there is nothing to check in the client.
            bool on = _guide != null && _guideStep == GuideStep.Done && CheckClient != null && PluginInstalled() && !_closing && !IsDisposed;
            if (on == _clientTimer.Enabled) return;
            if (on)
            {
                _clientTimer.Start();
                // The first answer right away, not after two seconds.
                if (IsHandleCreated) BeginInvoke(new Action(async () => await PollClientAsync()));
            }
            else
            {
                _clientTimer.Stop();
            }
        }

        internal async Task PollClientAsync()
        {
            Func<ClientLoadState> check = CheckClient;
            if (_checkingClient || check == null || _guide == null || _guideStep != GuideStep.Done || !PluginInstalled()) return;
            _checkingClient = true;
            try
            {
                ClientLoadState state = await Task.Run(check);
                if (IsDisposed || _guide == null) return;
                _clientState = state;
                if (_guideStep == GuideStep.Done) _guide.SetClientState(state);
            }
            catch (Exception ex)
            {
                Log.Error("Could not check the League client.", ex);
            }
            finally
            {
                _checkingClient = false;
            }
        }

        internal void HandleGuideAction(GuideAction action)
        {
            if (_guide == null || _busy) return;
            switch (action)
            {
                case GuideAction.Next:
                    _guidePenguError = null;
                    _guideStep = Guide.Next(_guideStep, _guide.PenguNeeded);
                    RenderGuide();
                    break;
                case GuideAction.Back:
                    _guidePenguError = null;
                    _guideStep = Guide.Previous(_guideStep, _guide.PenguNeeded);
                    RenderGuide();
                    break;
                case GuideAction.Skip:
                case GuideAction.Finish:
                    EndGuide();
                    break;
                case GuideAction.InstallPengu:
                    Fire(() => GuidePenguAsync(InstallPenguAsync));
                    break;
                case GuideAction.EnablePengu:
                    Fire(() => GuidePenguAsync(TogglePenguAsync));
                    break;
                case GuideAction.InstallSelected:
                    IList<string> keys = _guide.SelectedKeys;
                    Fire(() => InstallSelectedAsync(keys));
                    break;
                case GuideAction.OpenApp:
                    AppRow app = FindAppRow(_guide.ActionKey);
                    if (_controller != null && app != null)
                        Fire(() =>
                        {
                            _controller.OpenApp(app);
                            return Task.FromResult(0);
                        }, needsLock: false);
                    break;
            }
        }

        private AppRow FindAppRow(string key)
        {
            if (_state == null || key == null) return null;
            return _state.AppRows.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));
        }

        private bool PluginInstalled()
        {
            return _state != null && _state.CatalogRows.Any(r => r.Installed != null);
        }

        // Skip and Finish: saved in real runs, so the guide does not come back. Closing the window saves nothing.
        private void EndGuide()
        {
            if (_controller != null && Guide.ShouldPersist(_options)) _controller.MarkGuideDone();
            _root.SuspendLayout();
            _root.Controls.Remove(_guide);
            _guide.Dispose();
            _guide = null;
            UpdateClientTimer();
            _root.Controls.Add(_list, 0, 4);
            _pengu.Visible = true;
            _footer.Visible = true;
            _root.ResumeLayout();
            Render(_state ?? new ViewState());
        }

        // One app or plugin after another, skipping what is installed already; each failure is shown under its item
        // instead of in a dialog. A folder that needs administrator rights stops the run and offers the restart, as
        // everywhere else. A plugin without Pengu Loader's plugins folder waits for it.
        private async Task InstallSelectedAsync(IList<string> keys)
        {
            _guideErrors.Clear();
            foreach (string key in keys)
            {
                AppRow app = FindAppRow(key);
                PluginRow row = app != null ? null
                    : _state.CatalogRows.FirstOrDefault(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase));
                if (app == null && row == null) continue;
                if (app != null ? app.Installed != null : row.Installed != null) continue;
                if (row != null && _state.PluginsDir == null)
                {
                    _guideErrors[key] = Strings.Get("guide.install.needsPengu");
                    continue;
                }
                try
                {
                    if (app != null) await _controller.InstallOrUpdateAppAsync(app);
                    else await _controller.InstallOrUpdateAsync(row);
                }
                catch (NeedsAdminException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Log.Error("Installing " + key + " failed.", ex);
                    _guideErrors[key] = ErrorText.For(ex);
                }
            }
        }

        // A Pengu Loader action from the guide: its error goes into step 2 instead of a dialog. The administrator
        // question still comes as a dialog, since it needs an answer.
        private async Task GuidePenguAsync(Func<Task> work)
        {
            _guidePenguError = null;
            try
            {
                await work();
            }
            catch (Exception ex) when (!(ex is NeedsAdminException))
            {
                Log.Error("Pengu Loader action from the guide failed.", ex);
                _guidePenguError = ErrorText.For(ex);
            }
        }

        /// <summary>Reports a failed Pengu Loader install or switch-on: in step 2 while the guide is open, else in a dialog.</summary>
        internal void PenguFailed(string text)
        {
            if (_guide == null)
            {
                ShowMessage(text, MessageKind.Warning);
                return;
            }
            _guidePenguError = text;
            RenderGuide();
        }

        private void ShowMessage(string text, MessageKind kind)
        {
            MessageDialog.Show(this, text, kind);
        }

        private void ShowError(Exception ex)
        {
            string text = ErrorText.For(ex);
            if (ex is NeedsAdminException)
            {
                if (Prompt.Ask(this, text, Strings.Get("error.admin.button"))) RestartAsAdministrator();
                return;
            }
            ShowMessage(text, MessageKind.Warning);
        }

        private void RestartAsAdministrator()
        {
            try
            {
                Relaunch.Start(Application.ExecutablePath, _options.RawArgs, true, Handle);
                _closing = true;
                Close();
            }
            catch (Win32Exception ex)
            {
                // The administrator prompt was declined; keep running.
                Log.Error("Restart as administrator did not start.", ex);
            }
        }

        // ---- Actions ----

        private Task RunRowActionAsync(string action, PluginRow row)
        {
            switch (action)
            {
                case "install":
                case "update":
                    return _controller.InstallOrUpdateAsync(row);
                case "toggle":
                    bool enable = row.Installed == null || !row.Installed.Enabled;
                    return Task.Run(() => _controller.SetEnabled(row, enable));
                case "remove":
                    if (!Confirm(Strings.Format("plugin.remove.confirm", row.DisplayName(Strings.Lang)))) return Task.FromResult(0);
                    return Task.Run(() => _controller.Remove(row));
                default:
                    return Task.FromResult(0);
            }
        }

        private async Task RunAppActionAsync(string action, AppRow row)
        {
            string name = row.DisplayName(Strings.Lang);
            switch (action)
            {
                case "install":
                case "update":
                    // A running app keeps running; it says when the new version starts.
                    if (await _controller.InstallOrUpdateAppAsync(row))
                        _afterReload = () => Strings.Format("app.updated.restart", name);
                    break;
                case "open":
                    _controller.OpenApp(row);
                    break;
                case "remove":
                    if (!Confirm(Strings.Format("app.remove.confirm", name))) return;
                    await Task.Run(() => _controller.RemoveApp(row));
                    break;
                case "autostart-on":
                case "autostart-off":
                    _controller.SetAppStartWithWindows(row, action == "autostart-on");
                    break;
            }
        }

        // An app may have started or exited while the window was in the background: its row follows (no network).
        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (_controller == null || _busy || _closing || _guide != null || _state == null || _state.AppRows.Count == 0) return;
            try
            {
                _controller.RescanApps();
                ShowRescannedApps();
            }
            catch (Exception ex)
            {
                Log.Error("Could not look at the apps again.", ex);
            }
        }

        // A render replaces every button: on activation the click that activated the window would land on a
        // disposed one. So the list is rebuilt only when an app row shows something else.
        internal void ShowRescannedApps()
        {
            if (_state != null && AppListModel.Signature(_state.AppRows) != _shownApps) Render(_state);
        }

        private async Task InstallPenguAsync()
        {
            if (!await ClearBlockersAsync()) return;
            PenguSetupResult result = await _controller.InstallPenguAsync(Handle);
            if (result.Ok)
            {
                // The guide's step shows the result itself.
                if (_guide == null) _afterReload = () => Strings.Get("pengu.done");
                return;
            }
            PenguFailed(Strings.Format("error.pengu.step", result.FailedStep, result.ExitCode) + "\n\n" + Strings.Get("error.pengu.manual"));
            Relaunch.OpenFolder(Settings.DataDir());
        }

        private async Task TogglePenguAsync()
        {
            bool turnOn = _state.Pengu != null && !_state.Pengu.Activated;
            if (!turnOn && !Confirm(Strings.Get("pengu.disable.confirm"))) return;
            if (!await ClearBlockersAsync()) return;

            IntPtr owner = Handle;
            await Task.Run(() => _controller.SetPenguActive(turnOn, owner));

            // The exit code is not trusted: the reloaded state decides whether it worked.
            _afterReload = () =>
            {
                if (_state.Pengu != null && _state.Pengu.Activated == turnOn) return null;
                if (_guide == null) return Strings.Get("error.pengu.manual");
                PenguFailed(Strings.Get("error.pengu.manual"));
                return null;
            };
        }

        private Task ChoosePenguFolderAsync(string path)
        {
            if (!_controller.SetPenguDir(path))
                _afterReload = () => Strings.Get("folder.invalid");
            return Task.FromResult(0);
        }

        // Pengu Loader cannot be changed while the League client runs; the user closes it and retries.
        private async Task<bool> ClearBlockersAsync()
        {
            while (true)
            {
                var blockers = await Task.Run(() => _controller.RunningBlockers());
                if (blockers.Count == 0) return true;
                if (!Prompt.Ask(this, ErrorText.Blockers(blockers), Strings.Get("retry"))) return false;
            }
        }

        private async Task ApplySelfUpdateAsync()
        {
            await _controller.ApplyManagerUpdateAsync();
            await Task.Run(() => _controller.RestartBackground());
            Relaunch.Start(Application.ExecutablePath, _options.RawArgs);
            _closing = true;
            Close();
        }

        private bool Confirm(string text)
        {
            return MessageDialog.Confirm(this, text);
        }
    }
}
