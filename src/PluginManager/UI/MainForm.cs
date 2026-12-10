using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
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
        private readonly FlowLayoutPanel _list = new FlowLayoutPanel();
        private readonly Button _updateAll = new Button();
        private readonly CheckBox _autoUpdate = new CheckBox();

        private Font _bold;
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
            ClientSize = new Size(640, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Padding = new Padding(12);

            BuildLayout();
            ResumeLayout(false);
            PerformLayout();

            // Set after the scale pass, in device pixels.
            MinimumSize = SizeFromClientSize(PxSize(640, 440));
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
            _root.ColumnCount = 1;
            // A fixed 100% column: without it the column takes the widest child's preferred width (the one-line
            // footer) and every docked child is laid out wider than the window.
            _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _root.RowCount = 4;
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _banner.AutoSize = true;
            _banner.ColumnCount = 1;
            _banner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _banner.Dock = DockStyle.Fill;
            _banner.Margin = new Padding(0, 0, 0, 8);

            _pengu.Dock = DockStyle.Fill;
            _pengu.InstallRequested += () => Fire(InstallPenguAsync);
            _pengu.ToggleRequested += () => Fire(TogglePenguAsync);
            _pengu.FolderChosen += path => Fire(() => ChoosePenguFolderAsync(path));

            _list.Dock = DockStyle.Fill;
            _list.FlowDirection = FlowDirection.TopDown;
            _list.WrapContents = false;
            _list.AutoScroll = true;
            _list.Margin = new Padding(0);
            _list.SizeChanged += (s, e) => ApplyRowWidths();

            var footer = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0) };
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _updateAll.Name = "update-all";
            _updateAll.Text = Strings.Get("update.all");
            _updateAll.AutoSize = true;
            _updateAll.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _updateAll.MinimumSize = new Size(90, 28);
            _updateAll.Margin = new Padding(0);
            _updateAll.Enabled = false;
            _updateAll.Click += (s, e) => Fire(() => _controller.UpdateAllAsync());
            var note = new Label
            {
                Name = "restart-note",
                Text = Strings.Get("restart.note"),
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                // Left and right: the text wraps inside the middle column instead of widening the footer.
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(12, 0, 12, 0)
            };
            var log = new LinkLabel { Name = "open-log", Text = Strings.Get("open.log"), AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
            log.LinkClicked += (s, e) => Relaunch.OpenFolder(Settings.DataDir());
            footer.Controls.Add(_updateAll, 0, 0);
            footer.Controls.Add(note, 1, 0);
            footer.Controls.Add(log, 2, 0);

            _autoUpdate.Name = "auto-update";
            _autoUpdate.Text = Strings.Get("auto.update");
            _autoUpdate.AutoSize = true;
            _autoUpdate.Margin = new Padding(0, 8, 0, 0);
            _autoUpdate.Checked = true;
            _autoUpdate.Enabled = false;
            _autoUpdate.CheckedChanged += (s, e) =>
            {
                if (_rendering) return;
                bool on = _autoUpdate.Checked;
                Fire(() => Task.Run(() => _controller.SetAutoUpdate(on)), needsLock: false);
            };
            footer.RowCount = 2;
            footer.Controls.Add(_autoUpdate, 0, 1);
            footer.SetColumnSpan(_autoUpdate, 3);

            _root.Controls.Add(_banner, 0, 0);
            _root.Controls.Add(_pengu, 0, 1);
            _root.Controls.Add(_list, 0, 2);
            _root.Controls.Add(footer, 0, 3);
            Controls.Add(_root);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _bold != null) _bold.Dispose();
            base.Dispose(disposing);
        }

        // ---- Rendering ----

        internal void Render(ViewState state)
        {
            SuspendLayout();
            RenderBanner(state);
            _pengu.Render(state.Pengu);

            _list.SuspendLayout();
            ControlCleanup.ClearAndDispose(_list.Controls);
            foreach (PluginRow row in state.CatalogRows) AddRow(row);
            if (state.OtherRows.Count > 0)
            {
                _list.Controls.Add(new Label
                {
                    Name = "others-header",
                    Text = Strings.Get("others"),
                    AutoSize = true,
                    Font = _bold,
                    ForeColor = SystemColors.GrayText,
                    Margin = Pad(0, 14, 0, 2)
                });
                foreach (PluginRow row in state.OtherRows) AddRow(row);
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
                AddBanner(Strings.Format("self.update", state.ManagerUpdate.Version), "self-update", Strings.Get("self.update.button"),
                    () => Fire(ApplySelfUpdateAsync));
            if (state.NewerCatalogSchema)
                AddBanner(Strings.Get("catalog.newer"), null, null, null);
            if (state.LoadFailed)
                AddBanner(Strings.Get("load.failed"), "retry", Strings.Get("retry"), () => Fire(() => Task.FromResult(0)));
            else if (state.Offline)
                AddBanner(Strings.Get("offline"), "retry", Strings.Get("retry"), () => Fire(() => Task.FromResult(0)));
            _banner.Visible = _banner.Controls.Count > 0;
        }

        private void AddBanner(string text, string buttonName, string buttonText, Action onClick)
        {
            var line = new TableLayoutPanel
            {
                AutoSize = true,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                BackColor = SystemColors.Info,
                Padding = Pad(8, 6, 8, 6),
                Margin = Pad(0, 0, 0, 4)
            };
            line.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            line.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            line.Controls.Add(new Label
            {
                Name = "banner-text",
                Text = text,
                AutoSize = true,
                UseMnemonic = false,
                ForeColor = SystemColors.InfoText,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = new Padding(0)
            }, 0, 0);
            if (buttonName != null)
            {
                var button = new Button
                {
                    Name = buttonName,
                    Text = buttonText,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    MinimumSize = PxSize(72, 28),
                    Margin = Pad(12, 0, 0, 0),
                    Anchor = AnchorStyles.Right
                };
                button.Click += (s, e) => onClick();
                line.Controls.Add(button, 1, 0);
            }
            _banner.Controls.Add(line);
        }

        private void AddRow(PluginRow row)
        {
            var view = new PluginRowView(row, _bold);
            view.ActionRequested += (action, r) => Fire(() => RunRowActionAsync(action, r));
            _list.Controls.Add(view);
        }

        // Rows are as wide as the list, leaving room for a scroll bar so a long list never gets a horizontal one.
        private void ApplyRowWidths()
        {
            int width = Math.Max(Px(200), _list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            foreach (Control c in _list.Controls)
            {
                var view = c as PluginRowView;
                if (view != null) view.ApplyWidth(width);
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
