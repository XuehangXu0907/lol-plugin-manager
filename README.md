# 插件管家 / LoL Plugin Manager

## 中文

**插件管家**是一个给英雄联盟玩家用的小工具：一个 exe，双击就能用。它帮你装好 Pengu Loader，再一键安装、更新、开关、删除客户端插件（比如开黑助手 Lobby Buddy）。不用手动下载、解压、复制文件。

### 下载

到这里下载 `PluginManager.exe`：<https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest>

### 第一次打开

现在这个程序还没有数字签名，所以 Windows 会弹出蓝色的 SmartScreen 提示 "Windows 已保护你的电脑"。这是正常的，按这样做：

1. 点提示里的 **更多信息**
2. 点出现的 **仍要运行**

之后就不会再问了。

### 使用

1. 先关闭英雄联盟客户端。
2. 打开插件管家。如果还没有 Pengu Loader，点 **安装 Pengu Loader**，Windows 会问一次是否允许，点"是"。
3. 看到 "● 已启用" 就说明 Pengu Loader 装好了。
4. 在列表里点 **安装** 装你要的插件（比如开黑助手）。有新版本时点 **更新** 或 **全部更新**。
5. 重新打开英雄联盟客户端，插件就生效了。

### 它会改动你电脑上的什么

- **Pengu Loader 的文件夹**：安装或启用 Pengu Loader 时写入（需要一次 Windows 确认）。
- **Pengu Loader 里的 plugins 文件夹**：安装、更新、开关、删除插件。删除的插件会先放进回收站。
- **它自己的文件夹** `%LOCALAPPDATA%\Programs\LoL Plugin Manager\`：第一次运行时把自己复制到这里。
- **两个快捷方式**，都叫"插件管家"：一个在桌面，一个在开始菜单。
- 日志和设置放在 `%LOCALAPPDATA%\LoL Plugin Manager\`。

除此之外它不会动别的东西。以链接方式放进去的开发用插件文件夹，它不会改动。

### 日志在哪里

`%LOCALAPPDATA%\LoL Plugin Manager\log.txt`（安装 Pengu Loader 的过程另记在同一个文件夹的 `pengu-setup.log`）。出问题时，点窗口里的 **打开日志文件夹**，把这两个文件发给给你这个工具的朋友。

---

## English

**LoL Plugin Manager** (插件管家) is a small single-exe tool for League of Legends players. Double-click it and it sets up Pengu Loader for you, then installs, updates, turns on/off and removes client plugins (for example Lobby Buddy) with one click. No manual downloading, unzipping or copying.

### Download

Get `PluginManager.exe` here: <https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest>

### First run

The app is not code-signed yet, so Windows SmartScreen shows a blue box saying "Windows protected your PC" (in a Chinese Windows: "Windows 已保护你的电脑"). That is expected. Do this:

1. Click **More info** (更多信息).
2. Click **Run anyway** (仍要运行).

Windows will not ask again.

### How to use it

1. Close the League client first.
2. Open LoL Plugin Manager. If Pengu Loader is missing, click **Install Pengu Loader**. Windows asks for permission once; say yes.
3. When you see "● On" (● 已启用), Pengu Loader is ready.
4. Click **Install** next to a plugin. Click **Update** or **Update all** when a new version exists.
5. Reopen the League client; the plugins are active.

### What it changes on your PC

- **The Pengu Loader folder**: written when Pengu Loader is installed or turned on (one Windows permission prompt).
- **Pengu Loader's plugins folder**: plugins are installed, updated, switched on/off and removed there. A removed plugin goes to the Recycle Bin.
- **Its own folder** `%LOCALAPPDATA%\Programs\LoL Plugin Manager\`: on the first run it copies itself there.
- **Two shortcuts**, both named 插件管家: one on the Desktop, one in the Start menu.
- The log and settings live in `%LOCALAPPDATA%\LoL Plugin Manager\`.

Nothing else is touched. A plugin folder that is a link (used for development) is left alone.

### Where the log is

`%LOCALAPPDATA%\LoL Plugin Manager\log.txt` (the Pengu Loader install steps are logged separately in `pengu-setup.log` in the same folder). If something goes wrong, click **Open log folder** (打开日志文件夹) in the window and send both files to the friend who gave you this tool.

## License

MIT, see [LICENSE](LICENSE).
