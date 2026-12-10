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
            { "subtitle", new[] { "英雄联盟客户端插件 · 一键安装，自动更新", "Plugins for the League client · one-click install, automatic updates" } },
            { "plugins", new[] { "插件", "Plugins" } },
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
            { "auto.update", new[] { "开机后自动更新插件", "Update plugins automatically after sign-in" } },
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
