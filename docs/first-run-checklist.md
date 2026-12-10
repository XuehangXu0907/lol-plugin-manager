# First run of Leagueforge with a friend (checklist for the call)

中文在前，English below each item.

## 通话前 / Before the call

1. **决定朋友怎么拿到 exe / Decide how the friend gets the exe.** 两种都可以：(a) 先把仓库设为公开并发布 v1.0.0 release（见 `docs/release.md`），朋友从 `https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest/download/Leagueforge.exe` 下载；(b) 直接把 `src\PluginManager\bin\Release\net48\Leagueforge.exe` 发给朋友。仓库还没公开时，插件列表用 exe 里自带的那份，Leagueforge 自己的更新检查失败只记进日志，不影响使用。 Either works: (a) make the repo public and publish a v1.0.0 release first (see `docs/release.md`), then the friend downloads from `…/releases/latest/download/Leagueforge.exe`; or (b) send the Release-built `Leagueforge.exe` directly. Before the repo is public, the app uses the catalog built into the exe, and its own update check only logs the failure.
2. **问朋友这几件事 / Ask the friend:**
   - Windows 显示语言（中文还是英文）：决定界面语言。快捷方式都叫 "Leagueforge"。 Windows display language (Chinese or English): it decides the UI language. The shortcuts are named "Leagueforge" either way.
   - 显示缩放和分辨率（设置 → 系统 → 屏幕 → 缩放，比如 125%、150%）。 Display scaling and resolution (Settings → System → Display → Scale, e.g. 125%, 150%).
   - 以前装过 Pengu Loader 或插件吗？装在哪里？有没有旧名字的开黑助手（`room-shuffle`）？ Any existing Pengu Loader install or plugins? Where? An old Lobby Buddy under its former name (`room-shuffle`)?
   - 用的什么杀毒软件（Windows 安全中心、360、火绒、腾讯电脑管家……）。 Which antivirus they run (Windows Security, 360, Huorong, Tencent PC Manager, ...).
   - Windows 账户是不是管理员？不是的话，UAC 会要管理员密码。 Is their Windows account an administrator? If not, the UAC prompt asks for an administrator's password.
   - Windows 11 的话，"智能应用控制"开着吗（Windows 安全中心 → 应用和浏览器控制 → 智能应用控制设置）？ On Windows 11: is Smart App Control on (Windows Security → App & browser control → Smart App Control settings)?

## 通话中 / During the call

1. **发 exe / Send the exe.** 链接或文件（见上面第 1 条）。 The link or the file (see item 1 above).
2. **过 SmartScreen / Get past SmartScreen.** 朋友双击 `Leagueforge.exe`；出现 "Windows 已保护你的电脑" 时点 更多信息 → 仍要运行。Leagueforge 会把自己复制到 `%LOCALAPPDATA%\Programs\LoL Plugin Manager\` 再重新打开，这时可能**再出现一次**同样的提示，同样处理。 The friend runs it; at the blue box click More info → Run anyway. The app copies itself to `%LOCALAPPDATA%\Programs\LoL Plugin Manager\` and starts again from there, so the same box **may appear a second time**; handle it the same way.
   - **智能应用控制拦截 / Smart App Control blocks it**：提示里没有"仍要运行"时就停下，这台电脑用不了 Leagueforge。不要让朋友关掉智能应用控制：在多数 Windows 11 版本上，关掉以后只有重装系统才能再打开。改成手动安装 Pengu Loader（pengu.lol）和插件。 If there is no Run anyway, stop: the app cannot run on that PC. Do not have the friend turn Smart App Control off: on most Windows 11 versions it cannot be turned back on without reinstalling Windows. Install Pengu Loader (pengu.lol) and the plugins by hand instead.
   - **exe 不见了 / The exe disappeared**：杀毒软件可能把它隔离了，去隔离区看看。 The antivirus may have quarantined it; check its quarantine.
3. **引导第 1 步 / Guide step 1.** 第一次打开会显示四步引导（欢迎、Pengu Loader、选择插件、完成）。点 **开始**。 The first start shows the four-step guide (Welcome, Pengu Loader, Choose your plugins, All set). Click **Start**.
   - 没出现引导：Pengu Loader 已经开启而且装了插件，或者以前点过跳过/完成。直接用主窗口，下面第 5-7 步在主窗口里做（Pengu Loader 那一行和插件列表）。 No guide: Pengu Loader is already on with a plugin installed, or the guide was skipped or finished before. Use the main window; steps 5-7 below are its Pengu Loader row and plugin list.
4. **关闭客户端 / Close the League client.** 英雄联盟客户端必须是关闭的。 The client must be closed.
5. **安装 Pengu Loader（引导第 2 步）/ Install Pengu Loader (guide step 2).** 点 **安装 Pengu Loader**（已装未开启时是 **开启 Pengu Loader**）。弹出的"用户账户控制"里发布者显示 **未知发布者**，这是正常的，点 **是**。如果没看到弹窗，让朋友看任务栏上有没有闪烁的盾牌图标并点它。 Click it. The User Account Control prompt shows **Unknown publisher** (未知发布者); that is expected, click **Yes** (是). If no prompt appears, have the friend look for a flashing shield icon on the taskbar and click it.
6. **看状态 / Check the status.** 引导里这一步打勾，按钮变成 **下一步**（主窗口里显示 "● 已启用"）。 The step is ticked and its button becomes **Next** (in the main window: "● On", ● 已启用).
7. **装开黑助手（引导第 3 步）/ Install Lobby Buddy (guide step 3).** 开黑助手默认勾着，点 **安装所选**，下面应显示 "✓ 已安装 …"。 Lobby Buddy is ticked; click **Install selected** and expect "✓ Installed …" under it. (Main window: Install on its row.)
8. **自动更新（引导第 4 步）/ Automatic updates (guide step 4).** **开机后自动更新插件** 的开关应是打开的；以后插件在后台自动更新，记录在 `background.log`。 The **Update plugins automatically after sign-in** switch should be on; plugins then update in the background, logged in `background.log`.
9. **打开客户端 / Open the client.** 打开英雄联盟客户端。第 4 步会在几秒内显示客户端有没有加载 Pengu Loader；显示没加载时，点 **打开日志文件夹**。然后点 **完成**，在房间里应能看到开黑助手的齿轮。 Open the League client. Within seconds step 4 shows whether the client loaded Pengu Loader; if it says not loaded, click **Open log folder**. Then click **Finish**; Lobby Buddy's gear should appear in the lobby.

## 出问题时 / If anything fails

- 点 **打开日志文件夹**，把 `log.txt` 和 `pengu-setup.log` 发给我。 Click **Open log folder** and send `log.txt` and `pengu-setup.log`.
- 位置 / Location: `%LOCALAPPDATA%\LoL Plugin Manager\`.
- 在日志里找 IFEO 的值（`LeagueClientUx.exe` 的 `Debugger`）并记下来：它应该指向 Pengu Loader 的 `core.dll`。 Also note the IFEO value shown in the log (the `Debugger` of `LeagueClientUx.exe`); it should point to Pengu Loader's `core.dll`.
- 安装 Pengu Loader 失败时，提示里写着失败的步骤和代码 / When installing Pengu Loader fails, the message names the step and a code:
  - `setup`，代码 -3：安装程序在受保护的文件夹里重新校验时不对，没有运行。重试一次；还不行就看日志。 The setup failed its second check in the protected folder and was not run. Retry once; if it repeats, read the log.
  - `setup`，代码 -4：没能把安装程序复制到 `C:\Windows\Temp` 下受保护的文件夹。看日志。 The setup could not be copied into the protected folder under `C:\Windows\Temp`. Read the log.
  - `setup`，其他代码：Pengu Loader 的安装程序本身失败，看 `pengu-setup.log`。 Pengu Loader's own setup failed; read `pengu-setup.log`.
  - `locate`：装完找不到 Pengu Loader 的文件夹（`core.dll` 可能被杀毒软件隔离了）。 The installed folder was not found (the antivirus may have quarantined `core.dll`).
  - `activate`，代码 -1：客户端或 Pengu Loader 窗口还开着。 The League client or the Pengu Loader window is still open.
  - `verify`：启用后 IFEO 值没有写上，多半是杀毒软件拦了；看杀毒软件的拦截记录。 The IFEO value was not written after turning it on, most likely blocked by the antivirus; check its protection history.
  - `helper`：管理员那一步没有跑完（比如超时）。 The administrator step did not finish (for example a timeout).
- 手动安装 / By hand: 到 pengu.lol 下载 Pengu Loader，打开后点开关启用；再打开 Leagueforge 装插件。 Download Pengu Loader from pengu.lol, open it and click its switch; then open the manager to install plugins.
