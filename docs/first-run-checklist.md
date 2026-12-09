# First run with a friend (checklist for the call)

中文在前，English below each step.

1. **发链接 / Send the link.** `https://github.com/XuehangXu0907/lol-plugin-manager/releases/latest`
2. **过 SmartScreen / Get past SmartScreen.** 朋友下载并双击 `PluginManager.exe`；出现 "Windows 已保护你的电脑" 时点 更多信息 → 仍要运行。 The friend runs it; at the blue box click More info → Run anyway.
3. **关闭客户端 / Close the League client.** 英雄联盟客户端必须是关闭的。 The client must be closed.
4. **安装 Pengu Loader / Install Pengu Loader.** 点 **安装 Pengu Loader**，在 Windows 弹窗里点"是"。 Click it and accept the Windows prompt.
5. **看状态 / Check the status.** 应该显示 "● 已启用"。 Expect "● On" (● 已启用).
6. **装开黑助手 / Install Lobby Buddy.** 在列表里点 **安装**。 Click Install on its row.
7. **打开客户端 / Open the client.** 打开英雄联盟客户端，应能看到开黑助手。 Open the League client and look for Lobby Buddy.

## If anything fails / 出问题时

- 点 **打开日志文件夹**，把 `log.txt` 和 `pengu-setup.log` 发给我。 Click **Open log folder** and send `log.txt` and `pengu-setup.log`.
- 位置 / Location: `%LOCALAPPDATA%\LoL Plugin Manager\`.
- 在日志里找 IFEO 的值（`LeagueClientUx.exe` 的 `Debugger`）并记下来：它应该指向 Pengu Loader 的 `core.dll`。 Also note the IFEO value shown in the log (the `Debugger` of `LeagueClientUx.exe`); it should point to Pengu Loader's `core.dll`.
