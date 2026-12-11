# Plugin data files: champion win rates for Lobby Buddy — short design

Date: 2026-12-11. Status: approved in chat (see Decisions).

## Why

The Lobby Buddy Pengu plugin shows Hexdata's ARAM Mayhem champion win rates in champion select. It read
them from raw.githubusercontent.com, which is rate-limited for clients without a GitHub login and often
unreachable in China. The standalone Lobby Buddy app now reads the same table from the
`lobby-buddy-data` release, but the plugin cannot: it runs inside the League client's browser, and
GitHub release downloads send no `Access-Control-Allow-Origin` header (Pengu lifts that check only in
its opt-in Insecure Mode). Leagueforge is a desktop program with no such limit and already runs in the
background.

## Decisions (the user's)

- Leagueforge downloads the table and puts it in the plugin's folder; the plugin reads it there
  ("通过league forge下载到本地 然后提供给lobby buddy和 pengu plugin读取行吗").
- The plugin never reads raw.githubusercontent.com for the rates; without the local file it shows no
  rates ("不用去raw 读 没有就不显示").
- The standalone app keeps its own download from the release (it is for people without Pengu, who
  have no Leagueforge either).

## Design

**Catalog.** A catalog plugin may list data files:
`"data": [{ "file": "winrates.json", "url": "https://github.com/XuehangXu0907/lobby-buddy-data/releases/download/data/winrates.json" }]`.
Validation: `file` is a plain `.json` name (letters, digits, `.`, `_`, `-`; no path), `url` starts with
`https://`, no duplicate names. A bad entry fails the catalog like other bad fields. The field is
optional, so the schema stays 1 and Leagueforge 1.1.0 ignores it.

**When.** After every background check (after the plugin updates, which replace the whole folder) and
after an install or update from the window. Every installed catalog plugin with data gets it: enabled
or disabled, and also a linked developer folder (the plugin repository ignores `winrates.json`).

**How.** Download to the work folder, then check: at most 1 MiB and valid JSON (any shape; the plugin
checks the content). When the bytes differ from the file in the plugin folder, write a temporary file
next to it and swap it in, so the plugin never reads half a file. A failure is logged and keeps the old
file; it never fails the plugin update or the background check, and does not make it retry sooner.

**Plugin.** Reads `https://plugins/lobby-buddy/winrates.json` (the file next to its own modules, served
by Pengu) with `cache: 'no-store'` and a time query, because Pengu marks non-script files as cacheable
for a year. It reads at client start and on entering a Mayhem champion select; a missing or unusable
file means no rates. The old copy saved in DataStore by earlier versions is removed and never used.

## My calls

- Catalog-driven list instead of a hard-coded URL, so the source can move without a release.
- No daily limit in Leagueforge: one 6 KB download per background check (every 6 h) is cheap.
- No retry for data alone; the next background check tries again.

## Not changed

The plugin's update check (`version.json`) and Leagueforge's catalog still come from
raw.githubusercontent.com.
