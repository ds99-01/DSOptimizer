<!-- source: docs/tweaks/ux.explorer-this-pc.md sha256: c90d91aa53bcd04188f95e6ba70555100493ee878942c79e98284b5129d7f767 -->

# ux.explorer-this-pc – Open File Explorer to "This PC"

## Verdict for 26H2
In the program as a setting, risk: safe. On Windows 11 26H2 (Home and Pro) one registry value gives a visible effect (section "Observed effect"). The item is manual: `suggested=false`. Microsoft describes the option itself but doesn't give the registry value name; the test confirms it.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, value `LaunchTo`, **DWord**, set to `1` (`1` is "This PC"); `scope=user`, which means the signed-in user's setting.
- Other values according to Win11Debloat: `2` Home, `3` Downloads, `4` OneDrive. The program doesn't set them.

## Sources
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows – Microsoft, accessed 2026-12-30: the "Open File Explorer to" option; no registry value name.
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common – Microsoft, accessed 2026-12-30: File Explorer settings among the data covered by Windows backup; no registry value names.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, as of 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, as of 2026-12-29) and unattend-generator (https://github.com/cschneegans/unattend-generator): the same value name and type. A hint, not proof of the effect.
- Test on Windows 11 Pro 26H2 (build 26300.9457) in English and Polish, 2026-11-12 and 2026-11-13: the value written by a script in a running session, the effect visible in screenshots without restarting File Explorer.

## Defaults on a fresh 26H2
Read on 2026-12-30 on the account used for the measurement and on a new account about 2 minutes after its first sign-in, build 26300.10251, Home (Polish) and Pro (English), the same on both: `LaunchTo` **no value**. Opening File Explorer and the taskbar page in Settings doesn't create it.

## Detection and undo
- Detection: `LaunchTo` = DWORD 1 -> `Applied`; no value, another value or another type -> `NotApplied`.
- Undo restores the state from before the first change from the program's change history (no value = deletion). When there is no entry, because the setting was already like this, the program deletes the value (`original` = `<RemoveEntry>`) and warns that it doesn't know the state from before the change.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- No warnings in the catalog.
- Not checked: whether, with a Microsoft account, sync or restoring a Windows backup brings this setting over from another computer.
- Not checked on Windows 11 24H2 and 25H2.

## VM test
Windows 11 26H2 (build 26300.10251), Home (Polish) and Pro (English), 2026-12-30: **Passed**. The program wrote the value and detected `Applied`, and undo restored the starting state, deliberately different from the Windows default. The administrator account stayed unchanged. The effect on screen after applying through the program was visible right away, after a File Explorer restart and after signing in again, and after undo the view came back. Not checked for this item: whether the banner about changed settings appears after a manual change in Windows; this was checked only for `ux.taskbar-left` on Pro. The values described in "Observed effect" were written and undone by a script.

## Observed effect
- **Home** (Polish Windows) and **Pro** (English Windows), 2026-12-30, build 26300.10251. Method: File Explorer window titles from the accessibility tree, screenshots.
- The same result on both: before the change Win+E, the taskbar icon and a new tab (Ctrl+T) started at "Home", after the write all three start at "This PC", without restarting File Explorer.
- The setting stayed after a File Explorer restart, signing in again, a computer restart and 15 minutes of work with a network connection. After undo File Explorer starts at "Home" again.
