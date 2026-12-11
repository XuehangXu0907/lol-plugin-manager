# Leagueforge

<img src="assets/icon/leagueforge.svg" width="64" alt="">

## 中文

**Leagueforge**（以前叫插件管家）是一个给英雄联盟玩家用的小工具：一个 exe，双击就能用。它帮你装好 Pengu Loader，再一键安装、更新、开关、删除客户端插件（比如开黑助手 Lobby Buddy）。不用手动下载、解压、复制文件。

### 下载

直接下载 `Leagueforge.exe`：<https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest/download/Leagueforge.exe>（发布页：<https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest>）

也可以直接从给你这个工具的朋友那里拿到这个 exe（比如聊天软件发文件），用起来一样。

### 第一次打开

现在这个程序还没有数字签名，所以 Windows 可能会弹出蓝色的 SmartScreen 提示 "Windows 已保护你的电脑"。这是正常的，按这样做：

1. 点提示里的 **更多信息**
2. 点出现的 **仍要运行**

第一次运行时，Leagueforge 会把自己复制到固定的位置，再从那里重新打开。这时**可能还会再出现一次**同样的蓝色提示，同样点 **更多信息** → **仍要运行** 就行。

- **Windows 11 的"智能应用控制"**：如果弹出的是"智能应用控制已阻止可能不安全的应用"，而且没有"仍要运行"，说明这台电脑开着智能应用控制，它会拦下所有没有签名的程序。这种情况就先停下：这台电脑上打不开 Leagueforge。不要为了这个工具去关智能应用控制：在多数 Windows 11 版本上，关掉以后只有重装系统才能再打开。Pengu Loader 和插件可以手动安装，请找给你这个工具的朋友帮忙。
- **杀毒软件**：Windows 安全中心或其他杀毒软件可能把 `Leagueforge.exe` 隔离，或者拦下 Pengu Loader 的启用。如果 exe 突然不见了，或者提示在 "verify" 这一步失败，请看杀毒软件的隔离区 / 保护历史记录。

### 第一次设置：引导

还没装好时（没有 Pengu Loader、它没开启，或者一个插件都没装），Leagueforge 打开后会先显示四步引导：

1. **欢迎**：说明它要做什么，点 **开始**。
2. **Pengu Loader**：先关闭英雄联盟客户端，再点 **安装 Pengu Loader**（已经装了但没开启时是 **开启 Pengu Loader**）。Windows 会弹出一次"用户账户控制"确认，点 **是**（详见下面"使用"第 2 条）。装好后这一步打勾，按钮变成 **下一步**。
3. **选择插件**：勾选要装的插件（默认勾着开黑助手），点 **安装所选**。每个插件下面会显示装好了还是失败的原因。
4. **完成**：可以在这里开关自动更新。打开英雄联盟客户端后，这一步会显示客户端有没有加载 Pengu Loader。点 **完成** 回到主窗口。

随时可以点 **跳过引导**。跳过或完成后引导不再出现；中途关掉窗口的话，下次打开还会出现。

### 使用

1. 先关闭英雄联盟客户端。
2. 打开 Leagueforge。如果还没有 Pengu Loader，点 **安装 Pengu Loader**。Windows 会弹出一次"用户账户控制"确认，发布者显示 **未知发布者**，这是正常的，点 **是**。如果什么都没弹出来，看看任务栏上有没有一个闪烁的盾牌图标，点它。
3. 看到 "● 已启用" 就说明 Pengu Loader 装好了。
4. 在列表里点 **安装** 装你要的插件（比如开黑助手）。有新版本时点 **更新** 或 **全部更新**。
5. 重新打开英雄联盟客户端，插件就生效了。

### 自动更新

窗口下方的 **开机后自动更新插件** 默认是打开的。打开时，每次登录 Windows 后 Leagueforge 会在后台悄悄运行：一分钟后检查一次，之后每 6 小时检查一次（电脑睡眠醒来后也会补上），把已经装好的插件更新到最新版。它不弹窗口，不要管理员权限，不装 Pengu Loader，也不更新 Leagueforge 自己（这两样还是打开窗口时做）。英雄联盟客户端开着的时候更新的插件，重启客户端后生效；开黑助手会在客户端里提示你点一下重新加载。

每次后台检查和每次在窗口里安装或更新插件时，它还会下载插件需要的数据文件：开黑助手在海克斯大乱斗选英雄时显示的英雄胜率（`winrates.json`，数据来源：Hexdata（hexdata.com.cn），从 GitHub 上的 lobby-buddy-data 下载）。开黑助手只读插件文件夹里的这份文件；没有它就不显示胜率。

不想要自动更新，就把窗口里的开关关掉（胜率也就不再更新）。后台运行的记录在 `%LOCALAPPDATA%\LoL Plugin Manager\background.log`。

### 它会改动你电脑上的什么

- **Pengu Loader 的文件夹**：安装或启用 Pengu Loader 时写入（需要一次 Windows 确认）。
- **Pengu Loader 里的 plugins 文件夹**：安装、更新、开关、删除插件，并写入插件的数据文件（如 `lobby-buddy\winrates.json`）。删除的插件会先放进回收站。
- **它自己的文件夹** `%LOCALAPPDATA%\Programs\LoL Plugin Manager\`：第一次运行时把自己复制到这里（文件夹名沿用旧版本，这样升级后还在原处）。
- **两个快捷方式**，一个在桌面，一个在开始菜单，都叫 "Leagueforge"。从旧版本（插件管家）升级时，旧名字的快捷方式会换成新的。
- **一个开机启动的快捷方式** `Leagueforge.lnk`，放在 Windows 的"启动"文件夹里，只在打开自动更新时存在。它也会出现在任务管理器的"启动应用"里。
- 日志和设置放在 `%LOCALAPPDATA%\LoL Plugin Manager\`。
- **临时文件**：下载的插件包和 Pengu Loader 安装程序放在 `%TEMP%\lol-plugin-manager\`，用完就删。安装 Pengu Loader 时，安装程序会先复制到 `C:\Windows\Temp\lol-plugin-manager-…` 这个只有管理员能改的文件夹，在那里重新校验后再运行，装完就删掉。

除此之外它不会动别的东西。以链接方式放进去的开发用插件文件夹，它不会改动。

### 日志在哪里

`%LOCALAPPDATA%\LoL Plugin Manager\log.txt`（安装 Pengu Loader 的过程另记在同一个文件夹的 `pengu-setup.log`）。出问题时，点窗口里的 **打开日志文件夹**，把这两个文件发给给你这个工具的朋友。

### 出问题时

也可以手动安装 Pengu Loader：到 <https://pengu.lol> 下载，打开后点开关启用。之后再打开 Leagueforge，它会找到 Pengu Loader，插件照样可以一键安装。

---

## English

**Leagueforge** (formerly LoL Plugin Manager, 插件管家) is a small single-exe tool for League of Legends players. Double-click it and it sets up Pengu Loader for you, then installs, updates, turns on/off and removes client plugins (for example Lobby Buddy) with one click. No manual downloading, unzipping or copying.

### Download

Download `Leagueforge.exe` directly: <https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest/download/Leagueforge.exe> (release page: <https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest>)

You can also get the exe straight from the friend who gave you this tool (for example as a file in a chat app); it works the same.

### First run

The app is not code-signed yet, so Windows SmartScreen may show a blue box saying "Windows protected your PC" (in a Chinese Windows: "Windows 已保护你的电脑"). That is expected. Do this:

1. Click **More info** (更多信息).
2. Click **Run anyway** (仍要运行).

On the first run the app copies itself to a fixed place and starts again from there. The same blue box **may appear once more** at that point; click **More info** → **Run anyway** again.

- **Windows 11 Smart App Control**: if the message says Smart App Control blocked an app that may be unsafe, and there is no "Run anyway", Smart App Control is on and blocks every unsigned app. Stop there: this tool cannot run on that PC. Do not turn Smart App Control off for it: on most Windows 11 versions it cannot be turned back on without reinstalling Windows. Pengu Loader and the plugins can be installed by hand; ask the friend who gave you this tool for help.
- **Antivirus**: Windows Security or another antivirus may quarantine `Leagueforge.exe` or block turning Pengu Loader on. If the exe disappears, or the app reports a failure at step "verify", look at the antivirus's quarantine or protection history.

### First setup: the guide

While setup is incomplete (no Pengu Loader, Pengu Loader off, or no plugin installed), Leagueforge opens with a four-step guide:

1. **Welcome**: what it does. Click **Start**.
2. **Pengu Loader**: close the League client, then click **Install Pengu Loader** (**Turn on Pengu Loader** when it is installed but off). Windows shows one User Account Control prompt; click **Yes** (see step 2 of "How to use it" below). When it is ready the step is ticked and the button becomes **Next**.
3. **Choose your plugins**: tick the plugins to install (Lobby Buddy is ticked) and click **Install selected**. Each plugin shows whether it was installed or why it failed.
4. **All set**: turn automatic updates on or off. Once the League client is open, this step shows whether the client loaded Pengu Loader. **Finish** leads to the main window.

**Skip the guide** is on every step. After Skip or Finish the guide does not come back; if you close the window halfway, it shows again next time.

### How to use it

1. Close the League client first.
2. Open Leagueforge. If Pengu Loader is missing, click **Install Pengu Loader**. Windows shows one User Account Control prompt whose publisher reads **Unknown publisher** (未知发布者); that is expected, click **Yes** (是). If nothing appears, look for a flashing shield icon on the taskbar and click it.
3. When you see "● On" (● 已启用), Pengu Loader is ready.
4. Click **Install** next to a plugin. Click **Update** or **Update all** when a new version exists.
5. Reopen the League client; the plugins are active.

### Automatic updates

**Update plugins automatically after sign-in** (开机后自动更新插件), at the bottom of the window, is on by default. While it is on, the manager runs quietly in the background after every Windows sign-in: it checks one minute later and then every 6 hours (also right after the PC wakes from sleep) and updates the plugins you have installed. It shows no window, needs no administrator rights, never installs Pengu Loader and never updates itself (opening the window still does both). A plugin updated while the League client is open takes effect after a client restart; Lobby Buddy offers a one-click reload in the client.

Each background check, and each install or update from the window, also downloads the data files a plugin needs: the champion win rates Lobby Buddy shows in ARAM Mayhem champion select (`winrates.json`; data source: Hexdata (hexdata.com.cn), downloaded from lobby-buddy-data on GitHub). Lobby Buddy reads only this file in its plugin folder; without it, no rates show.

To turn automatic updates off, turn the switch off (the rates then stop updating too). The background runs are logged in `%LOCALAPPDATA%\LoL Plugin Manager\background.log`.

### What it changes on your PC

- **The Pengu Loader folder**: written when Pengu Loader is installed or turned on (one Windows permission prompt).
- **Pengu Loader's plugins folder**: plugins are installed, updated, switched on/off and removed there, and their data files are written there (e.g. `lobby-buddy\winrates.json`). A removed plugin goes to the Recycle Bin.
- **Its own folder** `%LOCALAPPDATA%\Programs\LoL Plugin Manager\`: on the first run it copies itself there (the folder keeps the old name, so an update stays in place).
- **Two shortcuts**, one on the Desktop and one in the Start menu, both named "Leagueforge". An update from the old version replaces its shortcuts ("LoL Plugin Manager" or "插件管家") with these.
- **A Startup shortcut** `Leagueforge.lnk` in Windows' Startup folder, only while automatic updates are on. It is also listed under Startup apps in Task Manager.
- The log and settings live in `%LOCALAPPDATA%\LoL Plugin Manager\`.
- **Temporary files**: downloaded plugin packages and the Pengu Loader setup go to `%TEMP%\lol-plugin-manager\` and are deleted after use. When Pengu Loader is installed, the setup is first copied to `C:\Windows\Temp\lol-plugin-manager-…`, a folder only administrators can change, checked again there, run, and the folder is deleted.

Nothing else is touched. A plugin folder that is a link (used for development) is left alone.

### Where the log is

`%LOCALAPPDATA%\LoL Plugin Manager\log.txt` (the Pengu Loader install steps are logged separately in `pengu-setup.log` in the same folder). If something goes wrong, click **Open log folder** (打开日志文件夹) in the window and send both files to the friend who gave you this tool.

### If something goes wrong

You can also install Pengu Loader by hand: download it from <https://pengu.lol>, open it and click its switch. Then open Leagueforge again; it finds Pengu Loader and installs plugins with one click as usual.

## License

MIT, see [LICENSE](LICENSE).
