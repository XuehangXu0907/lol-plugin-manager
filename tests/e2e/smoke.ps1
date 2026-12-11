# End-to-end smoke test: drives the real Leagueforge.exe on FAKE Pengu folders with UI Automation.
# Safety: the exe is only started with --pengu-dir pointing under -Root; the real D:\Pengu Loader and the
# IFEO value are only read (before and after) and must not change. Never clicks pengu-install / pengu-toggle, nor the
# guide's Pengu Loader button. Apps install only into --apps-dir under -Root; app-open and guide-open are never clicked
# (the fake app is a copy of Leagueforge itself).
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$Root,
    [string]$ShotDir = 'E:\tmp\plm-shots'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class PlmNative
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr addr, UIntPtr size, uint type, uint protect);
    [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr h, IntPtr addr, UIntPtr size, uint type);
    [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, UIntPtr size, out UIntPtr read);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    static readonly uint WM_GETCONTROLNAME = RegisterWindowMessage("WM_GETCONTROLNAME");

    [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr hwnd, uint id, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object acc);

    // The MSAA state of a control (OBJID_CLIENT, CHILDID_SELF), or -1. Owner-drawn WinForms check boxes are plain
    // buttons to UI Automation's Win32 proxy, but their own accessible object reports STATE_SYSTEM_CHECKED (0x10).
    public static int GetAccState(IntPtr hwnd)
    {
        object state = GetAcc(hwnd, "accState");
        return state == null ? -1 : Convert.ToInt32(state);
    }

    // The MSAA name of a control: a WinForms control's AccessibleName, which UI Automation's Win32 proxy does not
    // show for panels (it reads their empty window text).
    public static string GetAccName(IntPtr hwnd)
    {
        return GetAcc(hwnd, "accName") as string;
    }

    static object GetAcc(IntPtr hwnd, string property)
    {
        Guid iid = new Guid("618736E0-3C3D-11CF-810C-00AA00389B71");
        object acc;
        if (AccessibleObjectFromWindow(hwnd, 0xFFFFFFFC, ref iid, out acc) != 0 || acc == null) return null;
        return acc.GetType().InvokeMember(property, System.Reflection.BindingFlags.GetProperty, null, acc, new object[] { 0 });
    }

    // Reads System.Windows.Forms.Control.Name of a WinForms control that lives in another process.
    public static string GetControlName(IntPtr hwnd)
    {
        const int capacity = 256;
        uint pid;
        GetWindowThreadProcessId(hwnd, out pid);
        // VM_OPERATION (0x8) | VM_READ (0x10) | VM_WRITE (0x20)
        IntPtr proc = OpenProcess(0x38, false, pid);
        if (proc == IntPtr.Zero) return null;
        IntPtr remote = IntPtr.Zero;
        try
        {
            remote = VirtualAllocEx(proc, IntPtr.Zero, (UIntPtr)(capacity * 2), 0x3000, 0x04);
            if (remote == IntPtr.Zero) return null;
            SendMessage(hwnd, WM_GETCONTROLNAME, (IntPtr)capacity, remote);
            byte[] buf = new byte[capacity * 2];
            UIntPtr read;
            if (!ReadProcessMemory(proc, remote, buf, (UIntPtr)buf.Length, out read)) return null;
            string s = Encoding.Unicode.GetString(buf);
            int nul = s.IndexOf('\0');
            return nul >= 0 ? s.Substring(0, nul) : s;
        }
        finally
        {
            if (remote != IntPtr.Zero) VirtualFreeEx(proc, remote, UIntPtr.Zero, 0x8000);
            CloseHandle(proc);
        }
    }
}
'@

# Report real pixel sizes so screenshots are not cropped on scaled displays.
[void][PlmNative]::SetProcessDPIAware()
$script:failed = 0
function Pass($name) { Write-Host "PASS $name" }
function Fail($name, $detail) { $script:failed++; Write-Host "FAIL ${name}: $detail" }
function Check($name, [bool]$ok, $detail) { if ($ok) { Pass $name } else { Fail $name $detail } }

# ---- read-only snapshots of the real install and IFEO ----
# Recursive listing of the real install. Junctions are listed with their target and never followed.
# Files: size and LastWriteTimeUtc (name only for the runtime file 'datastore', which a running client rewrites).
# Directories: name only (a directory mtime changes whenever anything else touches it).
function Get-Listing($dir) {
    $out = New-Object System.Collections.Generic.List[string]
    $walk = $null
    $walk = {
        param($path)
        $di = New-Object System.IO.DirectoryInfo($path)
        foreach ($e in ($di.GetFileSystemInfos() | Sort-Object Name)) {
            $isLink = ($e.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0
            $isDir = $e -is [System.IO.DirectoryInfo]
            if ($isLink) {
                $target = (Get-Item -LiteralPath $e.FullName -Force).Target
                $out.Add("L|$($e.FullName)|$($target -join ',')")
            } elseif ($isDir) {
                $out.Add("D|$($e.FullName)")
                & $walk $e.FullName
            } elseif ($e.Name -ieq 'datastore') {
                $out.Add("F|$($e.FullName)")
            } else {
                $out.Add(("F|{0}|{1}|{2}" -f $e.FullName, $e.Length, $e.LastWriteTimeUtc.Ticks))
            }
        }
    }
    if (Test-Path -LiteralPath $dir) { & $walk $dir }
    return ,$out.ToArray()
}
function Get-ListingDiff($before, $after) {
    $b = @{}; foreach ($x in @($before)) { $b[$x] = $true }
    $a = @{}; foreach ($x in @($after)) { $a[$x] = $true }
    $diff = New-Object System.Collections.Generic.List[string]
    foreach ($x in $b.Keys) { if (-not $a.ContainsKey($x)) { $diff.Add("- $x") } }
    foreach ($x in $a.Keys) { if (-not $b.ContainsKey($x)) { $diff.Add("+ $x") } }
    return ,$diff.ToArray()
}
function Get-Ifeo {
    $base = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive]::LocalMachine, [Microsoft.Win32.RegistryView]::Registry64)
    $key = $base.OpenSubKey('SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\LeagueClientUx.exe', $false)
    if ($key -eq $null) { return '<no key>' }
    $v = $key.GetValue('Debugger', '<no value>')
    $key.Close()
    return [string]$v
}

# ---- UI Automation helpers ----
# The real settings file: test flags must never write it (the guide neither reads nor saves guideDone there).
function Get-SettingsHash {
    $path = Join-Path $env:LOCALAPPDATA 'LoL Plugin Manager\settings.json'
    if (Test-Path -LiteralPath $path) { return (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
    return 'none'
}
function Get-Windows($proc) {
    $cond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $proc.Id)
    return @([System.Windows.Automation.AutomationElement]::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children, $cond))
}
function Get-NamedControls($window) {
    $map = @{}
    $all = $window.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    foreach ($el in $all) {
        $h = 0
        try { $h = $el.Current.NativeWindowHandle } catch { continue }
        if ($h -eq 0) { continue }
        $n = [PlmNative]::GetControlName([IntPtr]$h)
        if ($n) { $map[$n] = $el }
    }
    return $map
}
function Get-MainWindow($proc, $timeoutSec) {
    $end = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $end) {
        $proc.Refresh()
        if ($proc.HasExited) { throw "app exited early (code $($proc.ExitCode))" }
        if ($proc.MainWindowHandle -ne [IntPtr]::Zero) { return [System.Windows.Automation.AutomationElement]::FromHandle($proc.MainWindowHandle) }
        Start-Sleep -Milliseconds 300
    }
    throw 'main window did not appear'
}
# Windows of the app other than the main one. A modal dialog is owned by the main window, so UI Automation
# lists it as a Window descendant of the main window; top-level ones are included too.
function Get-OtherWindows($proc, $main) {
    $mainHandle = $main.Current.NativeWindowHandle
    $found = @{}
    $candidates = @(Get-Windows $proc)
    $candidates += @($main.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Window))))
    foreach ($w in $candidates) {
        $h = $w.Current.NativeWindowHandle
        if ($h -ne 0 -and $h -ne $mainHandle -and -not $found.ContainsKey($h)) { $found[$h] = $w }
    }
    return @($found.Values)
}
# Any other window means an error prompt (the Remove confirm dialog is handled separately).
function Assert-NoExtraWindow($proc, $main) {
    foreach ($w in (Get-OtherWindows $proc $main)) {
        throw "unexpected window '$($w.Current.Name)' appeared (error prompt?)"
    }
}
function Wait-Until($proc, $main, $timeoutSec, [scriptblock]$cond, $what) {
    $end = (Get-Date).AddSeconds($timeoutSec)
    while ((Get-Date) -lt $end) {
        if ($proc.HasExited) { throw "app exited while waiting for $what" }
        if (& $cond) { return }
        Assert-NoExtraWindow $proc $main
        Start-Sleep -Milliseconds 300
    }
    throw "timeout waiting for $what"
}
# While it works the app disables its content panel ('root'), not the window: wait for both.
function Wait-Enabled($proc, $main, $timeoutSec) {
    Wait-Until $proc $main $timeoutSec {
        if (-not $main.Current.IsEnabled) { return $false }
        $names = Get-NamedControls $main
        return (-not $names.ContainsKey('root')) -or $names['root'].Current.IsEnabled
    } 'window to be enabled again'
}
function Wait-Control($proc, $main, $name, $timeoutSec) {
    $found = $null
    Wait-Until $proc $main $timeoutSec {
        $m = Get-NamedControls $main
        if ($m.ContainsKey($name)) { $script:ctl = $m[$name]; return $true }
        return $false
    } "control '$name'"
    return $script:ctl
}
# A tick box or switch: On, Off or Indeterminate.
function Get-ToggleState($el) {
    $pat = $null
    if ($el.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pat)) { return [string]$pat.Current.ToggleState }
    $state = [PlmNative]::GetAccState([IntPtr]$el.Current.NativeWindowHandle)
    if ($state -lt 0) { return 'none' }
    if ($state -band 0x10) { return 'On' }
    return 'Off'
}
function Toggle-Element($el) {
    $pat = $null
    if ($el.TryGetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern, [ref]$pat)) { $pat.Toggle() }
    else { [void][PlmNative]::PostMessage([IntPtr]$el.Current.NativeWindowHandle, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) }
}
# A named control that is on screen (a hidden step chip may still be listed, off screen).
function Test-Shown($names, $name) {
    if (-not $names.ContainsKey($name)) { return $false }
    $el = $names[$name]
    return (-not $el.Current.IsOffscreen) -and (-not $el.Current.BoundingRectangle.IsEmpty)
}
function Click-Element($el) {
    $pat = $null
    if ($el.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pat)) { $pat.Invoke() }
    else { [void][PlmNative]::PostMessage([IntPtr]$el.Current.NativeWindowHandle, 0x00F5, [IntPtr]::Zero, [IntPtr]::Zero) }
}
# PrintWindow renders the window itself, so another window on top of it cannot end up in the picture.
function Save-Shot($main, $path) {
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $h = [IntPtr]$main.Current.NativeWindowHandle
    $rect = New-Object PlmNative+RECT
    [void][PlmNative]::GetWindowRect($h, [ref]$rect)
    $w = $rect.Right - $rect.Left; $ht = $rect.Bottom - $rect.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $ht)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    $ok = [PlmNative]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
    if (-not $ok) { Write-Host "Warning: PrintWindow returned false for $path" }
    Write-Host "Screenshot: $path"
}
function Start-App($exe, [string[]]$argList) {
    # Safety: every start must name a fake folder via --pengu-dir.
    $i = [array]::IndexOf($argList, '--pengu-dir')
    if ($i -lt 0 -or $i + 1 -ge $argList.Length) { throw 'refusing to start the app without --pengu-dir' }
    $dir = [System.IO.Path]::GetFullPath($argList[$i + 1])
    if ($dir -like 'D:\Pengu Loader*') { throw 'refusing to start the app on the real Pengu folder' }
    # Apps go into a folder under E:\tmp, never %LOCALAPPDATA%\Programs, the Start menu or the Startup folder.
    $j = [array]::IndexOf($argList, '--apps-dir')
    if ($j -lt 0 -or $j + 1 -ge $argList.Length) { throw 'refusing to start the app without --apps-dir' }
    $apps = [System.IO.Path]::GetFullPath($argList[$j + 1])
    if (-not $apps.StartsWith('E:\tmp\', [System.StringComparison]::OrdinalIgnoreCase)) { throw "refusing --apps-dir outside E:\tmp ($apps)" }
    # The catalog of this checkout, unless the phase names one: GitHub's main may not list the same apps and plugins.
    if ([array]::IndexOf($argList, '--catalog') -lt 0) { $argList = $argList + @('--catalog', (Join-Path $repo 'catalog.json')) }
    $quoted = ($argList | ForEach-Object { '"' + $_ + '"' }) -join ' '
    return Start-Process -FilePath $exe -ArgumentList $quoted -PassThru
}
function Stop-App($proc) {
    if ($proc -and -not $proc.HasExited) {
        [void]$proc.CloseMainWindow()
        if (-not $proc.WaitForExit(3000)) { $proc.Kill(); $proc.WaitForExit(5000) | Out-Null }
    }
}
# The same convention the app reads: export const VERSION = '<x>'.
function Read-Version($path) {
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    $m = [regex]::Match([System.IO.File]::ReadAllText($path), "export\s+const\s+VERSION\s*=\s*['""]([^'""]+)['""]")
    if ($m.Success) { return $m.Groups[1].Value }
    return $null
}
# Every named control (buttons, links, labels) must lie inside the content panel ('root'), and that panel
# inside the window: nothing may be cut off at the right edge at this machine's display scaling.
function Check-Layout($main, $label) {
    $names = Get-NamedControls $main
    if (-not $names.ContainsKey('root')) { Fail "$label layout" 'root panel not found'; return }
    $box = $names['root'].Current.BoundingRectangle
    $win = $main.Current.BoundingRectangle
    $bad = New-Object System.Collections.Generic.List[string]
    if ($box.Left -lt $win.Left -or $box.Right -gt $win.Right -or $box.Top -lt $win.Top -or $box.Bottom -gt $win.Bottom) {
        $bad.Add("root $box outside window $win")
    }
    $checked = 0
    foreach ($k in $names.Keys) {
        if ($k -eq 'root') { continue }
        $r = $names[$k].Current.BoundingRectangle
        if ($r.IsEmpty) { continue }
        $checked++
        if ($r.Left -lt $box.Left -or $r.Right -gt $box.Right -or $r.Top -lt $box.Top -or $r.Bottom -gt $box.Bottom) {
            $bad.Add("$k $r")
        }
    }
    Check "$label layout: $checked named controls inside the window $([int]$win.Width)x$([int]$win.Height)" (($bad.Count -eq 0) -and ($checked -gt 0)) ("outside root ${box}: " + ($bad -join '; '))
}

$Root = [System.IO.Path]::GetFullPath($Root).TrimEnd('')
$ci = [System.StringComparison]::OrdinalIgnoreCase
if ($Root.Equals('D:\Pengu Loader', $ci) -or $Root.StartsWith('D:\Pengu Loader\', $ci)) { Write-Host "FAIL root: refusing the real Pengu Loader folder ($Root)"; exit 1 }
if (-not $Root.StartsWith('E:\tmp\', $ci)) { Write-Host "FAIL root: refusing a Root that is not under E:\tmp ($Root)"; exit 1 }

$Exe = (Resolve-Path $Exe).Path
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Root = [System.IO.Path]::GetFullPath($Root).TrimEnd('\')
$real = 'D:\Pengu Loader'
$before = Get-Listing $real
$ifeoBefore = Get-Ifeo
# Test flags must never add the Startup shortcut of automatic updates.
$startupLinks = 'LoL Plugin Manager.lnk', 'Leagueforge.lnk' | ForEach-Object { Join-Path ([Environment]::GetFolderPath('Startup')) $_ }
$startupLinkBefore = ($startupLinks | ForEach-Object { Test-Path -LiteralPath $_ }) -join ','
# The real places of an installed app: its folder, its Start-menu and Startup shortcuts. Only read, before and after.
$realApp = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Lobby Buddy'),
    (Join-Path ([Environment]::GetFolderPath('Programs')) 'Lobby Buddy.lnk'),
    (Join-Path ([Environment]::GetFolderPath('Startup')) 'Lobby Buddy.lnk'))
function Get-RealAppState {
    ($realApp | ForEach-Object { if (Test-Path -LiteralPath $_) { "$_|" + (Get-Item -LiteralPath $_ -Force).LastWriteTimeUtc.Ticks } else { "$_|none" } }) -join ';'
}
$realAppBefore = Get-RealAppState
Write-Host "Recorded $($before.Count) entries under $real; IFEO Debugger = $ifeoBefore"

$pengu = Join-Path $Root 'pengu'
$plugins = Join-Path $pengu 'plugins'
$proc = $null
try {
    # ================= Phase 0: no Pengu Loader (the friend's first screen); look only, click nothing =================
    Write-Host '--- phase 0 ---'
    $noPengu = Join-Path $Root 'nopengu'
    New-Item -ItemType Directory -Force $noPengu | Out-Null
    $proc = Start-App $Exe @('--pengu-dir', $noPengu, '--release-dir', (Join-Path $Root 'releases'), '--no-self-install', '--apps-dir', (Join-Path $Root 'apps-phase0'))
    $main = Get-MainWindow $proc 30
    $ctl = Wait-Control $proc $main 'pengu-install' 90
    Wait-Enabled $proc $main 30
    Pass 'phase0 window loaded with pengu-install'
    Save-Shot $main (Join-Path $ShotDir 'phase0.png')
    Check-Layout $main 'phase0'
    $names = Get-NamedControls $main
    $pluginButtons = @($names.Keys | Where-Object { $_ -like '*:*' -and $_ -notlike 'app*:*' })
    Check 'phase0 offers no plugin buttons without Pengu Loader' ($pluginButtons.Count -eq 0) ("found: " + ($pluginButtons -join ', '))
    Check 'phase0 offers the app without Pengu Loader' ($names.ContainsKey('app-install:lobby-buddy-app')) 'app-install:lobby-buddy-app missing'
    $header = if ($names.ContainsKey('plugins-header')) { $names['plugins-header'].Current.Name } else { '' }
    Check 'phase0 plugins header says Pengu Loader is needed' ($header -like '*Pengu Loader*') "plugins-header is '$header'"
    Stop-App $proc; $proc = $null

    # ================= Phase 1: fake folder, local release dir =================
    Write-Host '--- phase 1 ---'
    $proc = Start-App $Exe @('--pengu-dir', $pengu, '--release-dir', (Join-Path $Root 'releases'), '--no-self-install', '--apps-dir', (Join-Path $Root 'apps-phase1'))
    $main = Get-MainWindow $proc 30
    $ctl = Wait-Control $proc $main 'update:lobby-buddy' 90
    Wait-Enabled $proc $main 30
    Pass 'phase1 window loaded with update:lobby-buddy'
    Save-Shot $main (Join-Path $ShotDir 'phase1.png')
    Check-Layout $main 'phase1'
    $names = Get-NamedControls $main
    Check 'phase1 auto-update switch shown but locked under test flags' ($names.ContainsKey('auto-update') -and -not $names['auto-update'].Current.IsEnabled) 'auto-update missing or enabled'

    $names = Get-NamedControls $main
    $linkButtons = @($names.Keys | Where-Object { $_ -like '*:dev-link' })
    Check 'dev-link has no buttons' ($linkButtons.Count -eq 0) ("found: " + ($linkButtons -join ', '))
    Check 'pengu-install not offered on a valid folder' (-not $names.ContainsKey('pengu-install')) 'pengu-install is present'

    # update
    Click-Element $names['update:lobby-buddy']
    $lb = Join-Path $plugins 'lobby-buddy\index.js'
    Wait-Until $proc $main 60 { (Read-Version $lb) -eq '1.4.0' } 'lobby-buddy 1.4.0 on disk'
    Wait-Enabled $proc $main 30
    Check 'update installs lobby-buddy 1.4.0' ((Read-Version $lb) -eq '1.4.0') "VERSION = $(Read-Version $lb)"
    Check 'update removes room-shuffle' (-not (Test-Path -LiteralPath (Join-Path $plugins 'room-shuffle'))) 'room-shuffle still exists'

    # The reloaded row reads VERSION back from the new index.js: 1.4.0 equals the latest, so it is current.
    $ctl = Wait-Control $proc $main 'toggle:lobby-buddy' 30
    $names = Get-NamedControls $main
    Check 'after update the row is current (no update button)' (-not $names.ContainsKey('update:lobby-buddy')) 'update:lobby-buddy is still offered'
    Check 'after update Update all is disabled' ($names.ContainsKey('update-all') -and -not $names['update-all'].Current.IsEnabled) 'update-all missing or enabled'

    # toggle off
    $ctl = Wait-Control $proc $main 'toggle:lobby-buddy' 30
    Click-Element $ctl
    $disabled = Join-Path $plugins 'lobby-buddy\index.js_'
    Wait-Until $proc $main 30 { Test-Path -LiteralPath $disabled } 'index.js_'
    Wait-Enabled $proc $main 30
    Check 'toggle turns lobby-buddy off' ((Test-Path -LiteralPath $disabled) -and -not (Test-Path -LiteralPath $lb)) 'index.js_ missing or index.js still present'

    # toggle on
    $ctl = Wait-Control $proc $main 'toggle:lobby-buddy' 30
    Click-Element $ctl
    Wait-Until $proc $main 30 { Test-Path -LiteralPath $lb } 'index.js back'
    Wait-Enabled $proc $main 30
    Check 'toggle turns lobby-buddy on again' ((Test-Path -LiteralPath $lb) -and -not (Test-Path -LiteralPath $disabled)) 'index.js missing or index.js_ still present'

    # remove (the confirm dialog is a separate window owned by the main window)
    $ctl = Wait-Control $proc $main 'remove:lobby-buddy' 30
    Click-Element $ctl
    $dialog = $null; $action = $null
    $end = (Get-Date).AddSeconds(15)
    while ((Get-Date) -lt $end -and $action -eq $null) {
        foreach ($w in (Get-OtherWindows $proc $main)) {
            $m = Get-NamedControls $w
            if ($m.ContainsKey('dialog-yes')) { $dialog = $w; $action = $m['dialog-yes']; break }
            if ($m.ContainsKey('prompt-action')) { $dialog = $w; $action = $m['prompt-action']; break }
            # The app confirms Remove with a standard Yes/No MessageBox (class #32770): its Yes button has control id 6.
            $idCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, '6')
            $yes = $w.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $idCond)
            if ($yes -ne $null) { $dialog = $w; $action = $yes; break }
        }
        Start-Sleep -Milliseconds 300
    }
    if ($action -eq $null) {
        $seen = (Get-OtherWindows $proc $main | ForEach-Object { "'" + $_.Current.Name + "' hwnd=" + $_.Current.NativeWindowHandle }) -join '; '
        throw "remove confirm dialog (dialog-yes, prompt-action or Yes button) did not appear; windows: $seen"
    }
    Click-Element $action
    $folder = Join-Path $plugins 'lobby-buddy'
    Wait-Until $proc $main 30 { -not (Test-Path -LiteralPath $folder) } 'lobby-buddy folder gone'
    Wait-Enabled $proc $main 30
    Check 'remove deletes the lobby-buddy folder' (-not (Test-Path -LiteralPath $folder)) 'folder still exists'

    $devJs = Join-Path $Root 'dev\index.js'
    Check 'dev folder untouched' ((Read-Version $devJs) -eq 'dev') "dev\index.js VERSION = $(Read-Version $devJs)"
    Check 'dev-link junction still there' (Test-Path -LiteralPath (Join-Path $plugins 'dev-link')) 'dev-link missing'
    Stop-App $proc; $proc = $null

    # ================= Phase 2: second fake folder, real GitHub download =================
    Write-Host '--- phase 2 ---'
    $root2 = Join-Path $Root 'phase2'
    & (Join-Path $PSScriptRoot 'make-fake-pengu.ps1') -Root $root2 -NoPlugins -AppExe $Exe | Out-Null
    $pengu2 = Join-Path $root2 'pengu'
    $proc = Start-App $Exe @('--pengu-dir', $pengu2, '--no-self-install', '--catalog', (Join-Path $repo 'catalog.json'), '--apps-dir', (Join-Path $root2 'apps'))
    $main = Get-MainWindow $proc 30
    $ctl = Wait-Control $proc $main 'install:lobby-buddy' 90
    Wait-Enabled $proc $main 30
    Pass 'phase2 window loaded with install:lobby-buddy'
    Save-Shot $main (Join-Path $ShotDir 'phase2.png')
    Check-Layout $main 'phase2'
    Click-Element $ctl
    $lb2 = Join-Path $pengu2 'plugins\lobby-buddy\index.js'
    Wait-Until $proc $main 180 { Test-Path -LiteralPath $lb2 } 'downloaded lobby-buddy index.js'
    Wait-Enabled $proc $main 60
    $v = Read-Version $lb2
    $ok = $false
    if ($v) { try { $ok = ([version]$v -ge [version]'1.3.1') } catch { $ok = $false } }
    Check 'phase2 install downloads lobby-buddy >= 1.3.1' $ok "VERSION = $v"
    Stop-App $proc; $proc = $null

    # ================= Phase 3: background mode, one check, no window =================
    Write-Host '--- phase 3 ---'
    $root3 = Join-Path $Root 'phase3'
    & (Join-Path $PSScriptRoot 'make-fake-pengu.ps1') -Root $root3 -AppExe $Exe | Out-Null
    $pengu3 = Join-Path $root3 'pengu'
    $plugins3 = Join-Path $pengu3 'plugins'
    $bgLog = Join-Path $env:LOCALAPPDATA 'LoL Plugin Manager\background.log'
    $logBefore = if (Test-Path -LiteralPath $bgLog) { (Get-Item -LiteralPath $bgLog).Length } else { 0 }
    $proc = Start-App $Exe @('--background', '--once', '--pengu-dir', $pengu3, '--release-dir', (Join-Path $root3 'releases'), '--no-self-install', '--apps-dir', (Join-Path $root3 'apps'))
    $exited = $proc.WaitForExit(120000)
    Check 'phase3 background --once exits by itself' $exited 'still running after 120 s'
    if ($exited) {
        Check 'phase3 exit code 0' ($proc.ExitCode -eq 0) "exit code $($proc.ExitCode)"
        $proc = $null
    }
    $lb3 = Join-Path $plugins3 'lobby-buddy\index.js'
    Check 'phase3 background updates lobby-buddy to 1.4.0' ((Read-Version $lb3) -eq '1.4.0') "VERSION = $(Read-Version $lb3)"
    Check 'phase3 background removes room-shuffle' (-not (Test-Path -LiteralPath (Join-Path $plugins3 'room-shuffle'))) 'room-shuffle still exists'
    Check 'phase3 dev folder untouched' ((Read-Version (Join-Path $root3 'dev\index.js')) -eq 'dev') 'dev\index.js changed'
    $logText = ''
    if (Test-Path -LiteralPath $bgLog) {
        $bytes = [System.IO.File]::ReadAllBytes($bgLog)
        if ($bytes.Length -gt $logBefore) { $logText = [System.Text.Encoding]::UTF8.GetString($bytes, [int]$logBefore, $bytes.Length - [int]$logBefore) }
    }
    Check 'phase3 background.log records the run' ($logText -match 'background mode starting \(once\)' -and $logText -match 'Background check done: updated 1, failed 0') "new log text: $logText"

    # ================= Phase 4: the first-run guide, forced with --guide (test flags save no setting) =================
    Write-Host '--- phase 4 ---'
    $settingsBefore = Get-SettingsHash
    $root4 = Join-Path $Root 'phase4'

    # 4a: no Pengu Loader. Welcome, Choose with the plugin ticked, then the Pengu Loader step: its install button is
    # read, never clicked; Skip leads to the main window.
    $noPengu4 = Join-Path $root4 'nopengu'
    New-Item -ItemType Directory -Force $noPengu4 | Out-Null
    $proc = Start-App $Exe @('--guide', '--pengu-dir', $noPengu4, '--release-dir', (Join-Path $Root 'releases'), '--no-self-install', '--apps-dir', (Join-Path $root4 'apps-4a'))
    $main = Get-MainWindow $proc 30
    $next = Wait-Control $proc $main 'guide-next' 90
    Wait-Enabled $proc $main 30
    Pass 'phase4 opens with the guide'
    Save-Shot $main (Join-Path $ShotDir 'guide-1.png')
    Check-Layout $main 'phase4 welcome'
    Click-Element $next
    $pluginBox = Wait-Control $proc $main 'guide-choice:lobby-buddy' 15
    Check 'phase4 choose leaves the plugin unticked without Pengu Loader' ((Get-ToggleState $pluginBox) -eq 'Off') "toggle state $(Get-ToggleState $pluginBox)"
    Toggle-Element $pluginBox
    Wait-Until $proc $main 15 { Test-Shown (Get-NamedControls $main) 'guide-step-pengu' } 'the Pengu Loader chip after ticking the plugin'
    Pass 'phase4 ticking the plugin adds the Pengu Loader step'
    Save-Shot $main (Join-Path $ShotDir 'guide-choose.png')
    Check-Layout $main 'phase4 choose'
    Click-Element (Get-NamedControls $main)['guide-next']
    Wait-Until $proc $main 15 { (Get-NamedControls $main)['guide-next'].Current.Name -in @([regex]::Unescape('\u5b89\u88c5 Pengu Loader'), 'Install Pengu Loader') } 'the Pengu Loader step offering to install it'
    Pass 'phase4 Pengu Loader step offers to install it (not clicked)'
    Save-Shot $main (Join-Path $ShotDir 'guide-2.png')
    Check-Layout $main 'phase4 pengu'
    Click-Element (Get-NamedControls $main)['guide-skip']
    Wait-Until $proc $main 15 { -not (Get-NamedControls $main).ContainsKey('guide') } 'the guide to close'
    Check 'phase4 skip shows the main window' ((Get-NamedControls $main).ContainsKey('pengu-install')) 'pengu-install missing'
    Stop-App $proc; $proc = $null

    # 4b: Pengu Loader present but off (a fake folder never is on) and Lobby Buddy missing: open at the Install step
    # (with Pengu Loader found the plugin is ticked by default, the app is not), install from the local release, then
    # Done and finish.
    & (Join-Path $PSScriptRoot 'make-fake-pengu.ps1') -Root $root4 -AppExe $Exe | Out-Null
    $pengu4 = Join-Path $root4 'pengu'
    Remove-Item -LiteralPath (Join-Path $pengu4 'plugins\room-shuffle') -Recurse -Force
    $proc = Start-App $Exe @('--guide-step', 'install', '--pengu-dir', $pengu4, '--release-dir', (Join-Path $root4 'releases'), '--no-self-install', '--apps-dir', (Join-Path $root4 'apps-4b'))
    $main = Get-MainWindow $proc 30
    $null = Wait-Control $proc $main 'guide-item:lobby-buddy' 90
    Wait-Enabled $proc $main 30
    $names = Get-NamedControls $main
    Check 'phase4 install step offers to install the ticked plugin' ($names['guide-next'].Current.Name -in @([regex]::Unescape('\u5b89\u88c5\u6240\u9009'), 'Install selected')) "guide-next is '$($names['guide-next'].Current.Name)'"
    Check 'phase4 install step lists only the ticked plugin' (-not $names.ContainsKey('guide-item:lobby-buddy-app')) 'guide-item:lobby-buddy-app is listed'
    Save-Shot $main (Join-Path $ShotDir 'guide-3.png')
    Check-Layout $main 'phase4 install'
    Click-Element $names['guide-next']
    $lb4 = Join-Path $pengu4 'plugins\lobby-buddy\index.js'
    Wait-Until $proc $main 60 { Test-Path -LiteralPath $lb4 } 'lobby-buddy installed from the local release'
    Wait-Enabled $proc $main 60
    Check 'phase4 guide installs lobby-buddy 1.4.0' ((Read-Version $lb4) -eq '1.4.0') "VERSION = $(Read-Version $lb4)"
    Wait-Until $proc $main 15 { (Get-NamedControls $main).ContainsKey('guide-result:lobby-buddy') } 'the installed mark under Lobby Buddy'
    Pass 'phase4 install step shows the plugin as installed'
    Save-Shot $main (Join-Path $ShotDir 'guide-3-installed.png')
    Click-Element (Get-NamedControls $main)['guide-next']
    $null = Wait-Control $proc $main 'guide-client-check' 15
    Pass 'phase4 done step shows the client check'
    Save-Shot $main (Join-Path $ShotDir 'guide-4.png')
    Check-Layout $main 'phase4 done'
    Click-Element (Get-NamedControls $main)['guide-next']
    Wait-Until $proc $main 15 { -not (Get-NamedControls $main).ContainsKey('guide') } 'the guide to close'
    Check 'phase4 finish shows the main window' ((Get-NamedControls $main).ContainsKey('remove:lobby-buddy')) 'remove:lobby-buddy missing'
    Stop-App $proc; $proc = $null
    $settingsAfter = Get-SettingsHash
    Check 'phase4 leaves settings.json unchanged' ($settingsAfter -eq $settingsBefore) "before $settingsBefore, after $settingsAfter"

    # ================= Phase 5: the guide with only the app, no Pengu Loader =================
    Write-Host '--- phase 5 ---'
    $root5 = Join-Path $Root 'phase5'
    $noPengu5 = Join-Path $root5 'nopengu'
    $apps5 = Join-Path $root5 'apps'
    if (Test-Path -LiteralPath $apps5) { Remove-Item -LiteralPath $apps5 -Recurse -Force }
    New-Item -ItemType Directory -Force $noPengu5 | Out-Null
    $appVersion = ((Get-Item -LiteralPath (Get-ChildItem -LiteralPath (Join-Path $Root 'releases') -Filter 'LobbyBuddy-*.exe' | Select-Object -First 1).FullName).VersionInfo.ProductVersion -split '\+')[0]
    $proc = Start-App $Exe @('--guide', '--pengu-dir', $noPengu5, '--release-dir', (Join-Path $Root 'releases'), '--no-self-install', '--apps-dir', $apps5)
    $main = Get-MainWindow $proc 30
    $next = Wait-Control $proc $main 'guide-next' 90
    Wait-Enabled $proc $main 30
    Click-Element $next
    $appBox = Wait-Control $proc $main 'guide-choice:lobby-buddy-app' 15
    $names = Get-NamedControls $main
    Check 'phase5 choose ticks the app without Pengu Loader' ((Get-ToggleState $appBox) -eq 'On') "toggle state $(Get-ToggleState $appBox)"
    Check 'phase5 choose leaves the plugin unticked' ((Get-ToggleState $names['guide-choice:lobby-buddy']) -eq 'Off') "toggle state $(Get-ToggleState $names['guide-choice:lobby-buddy'])"
    Check 'phase5 no Pengu Loader step for the app alone' (-not (Test-Shown $names 'guide-step-pengu')) 'guide-step-pengu is shown'
    Save-Shot $main (Join-Path $ShotDir 'guide-app-choose.png')
    Check-Layout $main 'phase5 choose'
    Click-Element $names['guide-next']
    $null = Wait-Control $proc $main 'guide-item:lobby-buddy-app' 15
    $names = Get-NamedControls $main
    Check 'phase5 Next goes straight to Install' ($names['guide-next'].Current.Name -in @([regex]::Unescape('\u5b89\u88c5\u6240\u9009'), 'Install selected')) "guide-next is '$($names['guide-next'].Current.Name)'"
    Click-Element $names['guide-next']
    $exe5 = Join-Path $apps5 'Lobby Buddy\LobbyBuddy.exe'
    $menu5 = Join-Path $apps5 'StartMenu\Lobby Buddy.lnk'
    Wait-Until $proc $main 60 { (Test-Path -LiteralPath $exe5) -and (Test-Path -LiteralPath $menu5) } 'the app and its Start-menu shortcut'
    Wait-Enabled $proc $main 30
    Pass 'phase5 installs the app and its Start-menu shortcut'
    $null = Wait-Control $proc $main 'guide-result:lobby-buddy-app' 15
    Save-Shot $main (Join-Path $ShotDir 'guide-app-install.png')
    Check-Layout $main 'phase5 install'
    Click-Element (Get-NamedControls $main)['guide-next']
    $null = Wait-Control $proc $main 'guide-open:lobby-buddy-app' 15
    $names = Get-NamedControls $main
    Pass 'phase5 done step offers Open (not clicked)'
    Check 'phase5 done step has the Start-with-Windows switch' ($names.ContainsKey('guide-autostart:lobby-buddy-app')) 'guide-autostart:lobby-buddy-app missing'
    Check 'phase5 no client check without a plugin' (-not $names.ContainsKey('guide-client-check')) 'guide-client-check is shown'
    Save-Shot $main (Join-Path $ShotDir 'guide-app-done.png')
    Check-Layout $main 'phase5 done'
    Click-Element $names['guide-next']
    Wait-Until $proc $main 15 { -not (Get-NamedControls $main).ContainsKey('guide') } 'the guide to close'
    $ver = Wait-Control $proc $main 'app-version:lobby-buddy-app' 15
    $verText = [PlmNative]::GetAccName([IntPtr]$ver.Current.NativeWindowHandle)
    Check "phase5 the Apps section shows version $appVersion" ($verText -like "*$appVersion*") "app-version is '$verText'"
    Check 'phase5 the Apps section offers Open and Remove' ((Get-NamedControls $main).ContainsKey('app-remove:lobby-buddy-app')) 'app-remove:lobby-buddy-app missing'
    Save-Shot $main (Join-Path $ShotDir 'main-apps.png')
    Check-Layout $main 'phase5 main'
    Stop-App $proc; $proc = $null
}
catch {
    Fail 'smoke run' $_.Exception.Message
}
finally {
    Stop-App $proc
}

# ---- the real install and IFEO must be exactly as before ----
try {
    $after = Get-Listing $real
    $ifeoAfter = Get-Ifeo
}
catch {
    Write-Host "FAIL real-install listing: $($_.Exception.Message)"
    exit 1
}
$diff = Get-ListingDiff $before $after
if ($ifeoAfter -cne $ifeoBefore) { $diff += "IFEO before '$ifeoBefore', after '$ifeoAfter'" }
$startupLinkAfter = ($startupLinks | ForEach-Object { Test-Path -LiteralPath $_ }) -join ','
$realAppAfter = Get-RealAppState
if ($realAppAfter -ne $realAppBefore) { Fail 'real app places' "an app folder or shortcut outside -Root changed (before: $realAppBefore; after: $realAppAfter)" }
if ($startupLinkAfter -ne $startupLinkBefore) { Fail 'startup shortcut' "The Startup shortcuts changed (old,new before: $startupLinkBefore; after: $startupLinkAfter)" }
if ($script:failed -gt 0) { Write-Host "FAILED: $($script:failed) check(s)" }
if ($diff.Count -gt 0) {
    Fail 'real install' "D:\Pengu Loader or IFEO changed; differing entries: $($diff -join ' ; ')"
}
if ($script:failed -gt 0) { exit 1 }
Write-Host 'D:\Pengu Loader and IFEO unchanged'
exit 0
