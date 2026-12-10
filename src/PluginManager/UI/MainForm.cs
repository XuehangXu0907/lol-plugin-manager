using System;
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

        public MainForm(Controller controller, Options options) : this(controller, options, 9F) { }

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
            _root.Controls.Add(BuildFooter(), 0, 5);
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
            DarkTitleBar.Apply(Handle);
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
            }
            base.Dispose(disposing);
        }

        // ---- Rendering ----

        internal void Render(ViewState state)
        {
            // Nothing is drawn while the cards are rebuilt; one repaint at the end instead of a flicker per control.
            bool frozen = IsHandleCreated && _root.Visible;
            if (frozen) SendMessage(_root.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            try
            {
                SuspendLayout();
                RenderBanner(state);
                _pengu.Render(state.Pengu);

                _list.SuspendLayout();
                ControlCleanup.ClearAndDispose(_list.Controls);
                if (state.CatalogRows.Count > 0)
                    _list.Controls.Add(new SectionHeader { Name = "plugins-header", Text = Strings.Get("plugins") + "  " + state.CatalogRows.Count });
                foreach (PluginRow row in state.CatalogRows) AddRow(row, false);
                if (state.OtherRows.Count > 0)
                {
                    _list.Controls.Add(new SectionHeader { Name = "others-header", Text = Strings.Get("others") + "  " + state.OtherRows.Count });
                    foreach (PluginRow row in state.OtherRows) AddRow(row, true);
                }
                _list.ResumeLayout();
                ApplyRowWidths();

                _updateAll.Enabled = PluginListModel.Updatable(state.CatalogRows.Concat(state.OtherRows)).Count > 0;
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

        // Cards always leave room for a scroll bar, so a long list never gets a horizontal one. Measured from the
        // list's outer width: its client width shrinks when the vertical bar appears, which would resize the cards.
        private void ApplyRowWidths()
        {
            int width = Math.Max(Px(200), _list.Width - SystemInformation.VerticalScrollBarWidth);
            foreach (Control c in _list.Controls)
            {
                var view = c as PluginRowView;
                if (view != null) view.ApplyWidth(width);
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
                ShowMessage(Strings.Get("busy.background"), MessageBoxIcon.Information);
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
            if (!string.IsNullOrEmpty(text)) ShowMessage(text, MessageBoxIcon.Information);
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _root.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private void ShowMessage(string text, MessageBoxIcon icon)
        {
            MessageBox.Show(this, text, Strings.Get("title"), MessageBoxButtons.OK, icon);
        }

        private void ShowError(Exception ex)
        {
            string text = ErrorText.For(ex);
            if (ex is NeedsAdminException)
            {
                if (Prompt.Ask(this, text, Strings.Get("error.admin.button"))) RestartAsAdministrator();
                return;
            }
            ShowMessage(text, MessageBoxIcon.Warning);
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

        private async Task InstallPenguAsync()
        {
            if (!await ClearBlockersAsync()) return;
            PenguSetupResult result = await _controller.InstallPenguAsync(Handle);
            if (result.Ok)
            {
                _afterReload = () => Strings.Get("pengu.done");
                return;
            }
            ShowMessage(Strings.Format("error.pengu.step", result.FailedStep, result.ExitCode) + "\n\n" + Strings.Get("error.pengu.manual"),
                MessageBoxIcon.Warning);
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
            _afterReload = () => _state.Pengu != null && _state.Pengu.Activated == turnOn ? null : Strings.Get("error.pengu.manual");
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
            return MessageBox.Show(this, text, Strings.Get("title"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}
