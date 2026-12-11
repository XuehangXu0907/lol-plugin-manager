using System;
using System.Collections.Generic;
using System.Globalization;

namespace PluginManager.UI
{
    /// <summary>All user-visible text, in Chinese (zh) and English (en). Unknown keys return the key itself.</summary>
    public static class Strings
    {
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "title", new[] { "Leagueforge", "Leagueforge" } },
            { "pengu.label", new[] { "Pengu Loader {0}", "Pengu Loader {0}" } },
            { "pengu.active", new[] { "● 已启用", "● On" } },
            { "pengu.inactive", new[] { "○ 未启用", "○ Off" } },
            { "pengu.enable", new[] { "启用", "Turn on" } },
            { "pengu.disable", new[] { "停用", "Turn off" } },
            { "pengu.disable.confirm", new[] { "停用后所有插件都不会加载，确定吗？", "With Pengu Loader off, no plugin loads. Turn it off?" } },
            { "pengu.change", new[] { "更改…", "Change…" } },
            { "pengu.install", new[] { "安装 Pengu Loader", "Install Pengu Loader" } },
            { "pengu.install.note", new[] { "会弹出一次 Windows 确认。请先关闭英雄联盟客户端。", "Windows will ask once for permission. Close the League client first." } },
            { "pengu.pick", new[] { "已经装了 Pengu Loader？选择它的文件夹", "Already have Pengu Loader? Choose its folder" } },
            { "pengu.done", new[] { "Pengu Loader 已安装并启用。请重新打开英雄联盟客户端。", "Pengu Loader is installed and on. Reopen the League client." } },
            { "folder.invalid", new[] { "这个文件夹里没有 Pengu Loader（找不到 core.dll）。", "This folder has no Pengu Loader (core.dll not found)." } },
            { "blockers", new[] { "请先关闭：{0}", "Please close first: {0}" } },
            { "blocker.league", new[] { "英雄联盟客户端", "League client" } },
            { "blocker.pengu", new[] { "Pengu Loader 窗口", "Pengu Loader window" } },
            { "list.separator", new[] { "、", ", " } },
            { "retry", new[] { "重试", "Retry" } },
            { "cancel", new[] { "取消", "Cancel" } },
            { "ok", new[] { "确定", "OK" } },
            { "yes", new[] { "是", "Yes" } },
            { "no", new[] { "否", "No" } },
            { "guide.step.welcome", new[] { "欢迎", "Welcome" } },
            { "guide.step.pengu", new[] { "Pengu Loader", "Pengu Loader" } },
            { "guide.step.choose", new[] { "选择", "Choose" } },
            { "guide.step.install", new[] { "安装", "Install" } },
            { "guide.step.done", new[] { "完成", "Done" } },
            { "guide.welcome.title", new[] { "欢迎使用 Leagueforge", "Welcome to Leagueforge" } },
            { "guide.welcome.body", new[] {
                "这里可以安装和更新我做的英雄联盟小工具：独立运行的应用，以及在客户端里运行的插件。跟着几步走就好。",
                "Install and update my League tools here: apps that run on their own, and plugins that run inside the client. A few steps and you are set." } },
            { "guide.pengu.title", new[] { "安装 Pengu Loader", "Install Pengu Loader" } },
            { "guide.pengu.body", new[] {
                "Pengu Loader 是一个免费工具，英雄联盟客户端通过它加载插件。请先关闭英雄联盟客户端。\n\n安装时 Windows 会问一次\u201C是否允许此应用对你的设备进行更改？\u201D，请点\u201C是\u201D。如果杀毒软件弹出提示，请选择允许。",
                "Pengu Loader is the free tool the League client loads plugins through. Close the League client first.\n\nWhile it installs, Windows asks once \u201CDo you want to allow this app to make changes to your device?\u201D: choose Yes. If your antivirus asks, allow it." } },
            { "guide.pengu.ready", new[] { "\u2713 Pengu Loader 已安装并开启", "\u2713 Pengu Loader is installed and on" } },
            { "guide.pengu.off", new[] { "Pengu Loader 已安装，但还没有开启。", "Pengu Loader is installed but not on yet." } },
            { "guide.choose.title", new[] { "选择要装的", "Choose what to install" } },
            { "guide.choose.body", new[] {
                "应用不需要 Pengu Loader，装好就能用。插件在英雄联盟客户端里运行，需要 Pengu Loader，勾选插件后下一步会帮你装好它。",
                "Apps work on their own. Plugins run inside the League client and need Pengu Loader; if you pick a plugin, the next step sets it up." } },
            { "guide.install.title", new[] { "安装所选", "Install your picks" } },
            { "guide.install.body", new[] { "下面这些会装到这台电脑上。", "These will be installed on this computer." } },
            { "guide.install.needsPengu", new[] { "需要先装好并开启 Pengu Loader", "Needs Pengu Loader installed and on first" } },
            { "guide.done.app", new[] { "{0} 已装好，开始菜单里也能找到它。", "{0} is installed. You can also find it in the Start menu." } },
            { "guide.done.body.apps", new[] { "可以直接在下面打开，也可以设成开机启动。", "Open it below, or let it start with Windows." } },
            { "guide.plugin.installed", new[] { "\u2713 已安装 {0}", "\u2713 Installed {0}" } },
            { "guide.plugin.failed", new[] { "没有装上：{0}", "Not installed: {0}" } },
            { "guide.done.title", new[] { "准备就绪", "All set" } },
            { "guide.done.body", new[] {
                "重新打开英雄联盟客户端后，插件就会生效。装了开黑助手的话，房间里会出现它的齿轮按钮。",
                "Restart the League client and the plugins take effect. With Lobby Buddy, its gear button appears in the lobby." } },
            { "guide.start", new[] { "开始", "Start" } },
            { "guide.next", new[] { "下一步", "Next" } },
            { "guide.back", new[] { "上一步", "Back" } },
            { "guide.install.pengu", new[] { "安装 Pengu Loader", "Install Pengu Loader" } },
            { "guide.enable.pengu", new[] { "开启 Pengu Loader", "Turn on Pengu Loader" } },
            { "guide.install.selected", new[] { "安装所选", "Install selected" } },
            { "guide.finish", new[] { "完成", "Finish" } },
            { "guide.skip", new[] { "跳过引导", "Skip the guide" } },
            { "client.notrunning", new[] { "打开英雄联盟客户端后，这里会显示插件有没有加载成功。", "Open the League client and this shows whether the plugins loaded." } },
            { "client.loaded", new[] { "\u2713 客户端已加载 Pengu Loader", "\u2713 The League client loaded Pengu Loader" } },
            { "client.notloaded", new[] { "客户端没有加载 Pengu Loader：完全退出客户端再重新打开。", "The League client did not load Pengu Loader: quit the client completely and open it again." } },
            { "client.unknown", new[] { "无法检查客户端有没有加载 Pengu Loader。", "Can't check whether the League client loaded Pengu Loader." } },
            { "guide.working", new[] { "正在处理，请稍候…", "Working, please wait…" } },
            { "subtitle", new[] { "英雄联盟小工具和客户端插件 · 一键安装，自动更新", "Apps and plugins for League · one-click install, automatic updates" } },
            { "plugins", new[] { "插件", "Plugins" } },
            { "plugins.needsPengu", new[] { "需要 Pengu Loader", "needs Pengu Loader" } },
            { "apps", new[] { "应用", "Apps" } },
            { "app.open", new[] { "打开", "Open" } },
            { "app.running", new[] { "运行中", "Running" } },
            { "app.running.old", new[] { "运行中的是旧版本，下次打开时用新版本", "The old version is running; the new one starts next time you open it" } },
            { "app.autostart", new[] { "开机启动", "Start with Windows" } },
            { "app.nochecksum", new[] { "这个版本没有校验码，不能安装", "This version has no checksum and cannot be installed" } },
            { "app.updated.restart", new[] { "{0} 已更新，下次打开时生效。", "{0} is updated. The new version starts the next time you open it." } },
            { "app.remove.confirm", new[] { "把 {0} 移到回收站？它的设置会保留。", "Move {0} to the Recycle Bin? Its settings stay." } },
            { "app.remove.running", new[] { "{0} 正在运行。请先右键托盘图标退出它。", "{0} is running. Exit it from its tray icon first." } },
            { "plugin.installed.chip", new[] { "已装 {0}", "Installed {0}" } },
            { "plugin.new.chip", new[] { "新版本 {0}", "New {0}" } },
            { "plugin.install", new[] { "安装", "Install" } },
            { "plugin.update", new[] { "更新", "Update" } },
            { "plugin.enable", new[] { "开启", "Turn on" } },
            { "plugin.disable", new[] { "关闭", "Turn off" } },
            { "plugin.remove", new[] { "删除", "Remove" } },
            { "plugin.remove.confirm", new[] { "把 {0} 移到回收站？", "Move {0} to the Recycle Bin?" } },
            { "plugin.current", new[] { "{0} 最新", "{0} up to date" } },
            { "plugin.outdated", new[] { "{0} → {1}", "{0} → {1}" } },
            { "plugin.off", new[] { "已关闭", "Off" } },
            { "plugin.linked", new[] { "开发版（链接）", "Development copy (link)" } },
            { "plugin.unknown", new[] { "版本未知", "Version unknown" } },
            { "others", new[] { "其他插件（不在列表里）", "Other plugins (not in the list)" } },
            { "update.all", new[] { "全部更新", "Update all" } },
            { "restart.note", new[] { "改动在重启英雄联盟客户端后生效", "Changes apply after you restart the League client" } },
            { "offline", new[] { "连不上 GitHub，稍后再试", "Can't reach GitHub. Try again later." } },
            { "load.failed", new[] { "读取当前状态时出错了，请点重试。", "Something went wrong while loading. Please try again." } },
            { "catalog.newer", new[] { "插件列表需要新版 Leagueforge，请先更新 Leagueforge。", "The plugin list needs a newer Leagueforge. Please update it first." } },
            { "self.update", new[] { "Leagueforge 有新版本 {0}", "Leagueforge {0} is available" } },
            { "self.update.button", new[] { "更新", "Update" } },
            { "open.log", new[] { "打开日志文件夹", "Open log folder" } },
            { "auto.update", new[] { "开机后自动更新", "Update automatically after sign-in" } },
            { "busy.background", new[] { "后台正在更新插件，请过几秒再试。", "Plugins are being updated in the background. Try again in a few seconds." } },
            { "error.busy", new[] { "文件正在被使用。请关闭英雄联盟客户端后再试。", "A file is in use. Close the League client and try again." } },
            { "error.admin", new[] { "没有权限写入 {0}。", "No permission to write to {0}." } },
            { "error.admin.button", new[] { "以管理员身份重新打开", "Reopen as administrator" } },
            { "error.linked", new[] { "{0} 是链接文件夹（开发用），不会改动它。", "{0} is a linked folder (for development) and is left alone." } },
            { "error.badzip", new[] { "下载的插件包不对：{0}", "The downloaded plugin package is wrong: {0}" } },
            { "error.checksum", new[] { "下载的文件校验失败，请重试。", "The download failed its check. Try again." } },
            { "error.network", new[] { "下载失败：{0}", "Download failed: {0}" } },
            { "error.uac", new[] { "你取消了 Windows 的确认，所以没有安装 Pengu Loader。", "You declined the Windows prompt, so Pengu Loader was not installed." } },
            { "error.pengu.step", new[] { "安装 Pengu Loader 时在\"{0}\"这一步失败（代码 {1}）。", "Installing Pengu Loader failed at step \"{0}\" (code {1})." } },
            { "error.pengu.manual", new[] { "请把日志发给给你这个工具的朋友。也可以手动安装：到 pengu.lol 下载 Pengu Loader，打开后点开关启用。", "Send the log to the friend who gave you this tool. To install by hand, download Pengu Loader from pengu.lol, open it and click its switch." } },
            { "error.unexpected", new[] { "出错了：{0}", "Something went wrong: {0}" } },
        };

        public static string Lang { get; private set; } = "en";

        public static string LanguageFor(CultureInfo culture)
        {
            return string.Equals(culture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase) ? "zh" : "en";
        }

        public static void UseLanguage(string lang)
        {
            Lang = lang == "zh" ? "zh" : "en";
        }

        public static string Get(string key)
        {
            string[] pair;
            return Table.TryGetValue(key, out pair) ? pair[Lang == "zh" ? 0 : 1] : key;
        }

        public static string Format(string key, params object[] args)
        {
            string text = Get(key);
            return Table.ContainsKey(key) ? string.Format(CultureInfo.InvariantCulture, text, args) : text;
        }

        public static IEnumerable<string> Keys
        {
            get { return Table.Keys; }
        }
    }
}
