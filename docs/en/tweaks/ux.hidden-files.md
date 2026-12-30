<!-- source: docs/tweaks/ux.hidden-files.md sha256: c4bef46ff5bd74a385bce935101c8309c230de6202bb0634c63804ffe91e917e -->

# ux.hidden-files – Show hidden files and folders

## Verdict for 26H2
In the program as a setting, risk: safe. On Windows 11 26H2 (Home and Pro) one registry value gives a visible effect (section "Observed effect"). The item is manual: `suggested=false`.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, value `Hidden`, **DWord**, set to `1` (`1` shows hidden files, `2` doesn't); `scope=user`, which means the signed-in user's setting.
- `ShowSuperHidden` in the same key, which controls showing protected system files, stays unchanged.
- Hidden folders include AppData and ProgramData. After the change you can open them without typing the path.

## Sources
- Definition in Windows Folder Options: `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Folder\Hidden` (`1` shows, `2` doesn't, default `2`), read 2026-12-30, build 26300.10251. WinUtil writes `0` when undoing; the program doesn't, because the Windows definition has no such value.
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows – Microsoft, accessed 2026-12-30: hidden items in File Explorer; no registry value name.
- Reading of the attributes of the AppData and ProgramData folders on Windows 11 Pro (build 26200), 2026-12-30: both have the Hidden attribute.
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common – Microsoft, accessed 2026-12-30: File Explorer settings among the data covered by Windows backup; no registry value names.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, as of 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, as of 2026-12-29) and unattend-generator (https://github.com/cschneegans/unattend-generator): the same value name and type. A hint, not proof of the effect.
- Test on Windows 11 Pro 26H2 (build 26300.9457) in English and Polish, 2026-11-12 and 2026-11-13: the value written by a script in a running session, the effect visible in screenshots without restarting File Explorer.

## Defaults on a fresh 26H2
Read on 2026-12-30 on the account used for the measurement and on a new account about 2 minutes after its first sign-in, build 26300.10251, Home (Polish) and Pro (English), the same on both: `Hidden` = **DWORD 2**, `ShowSuperHidden` = **DWORD 0**.

## Detection and undo
- Detection: `Hidden` = DWORD 1 -> `Applied`; no value, another value or another type -> `NotApplied`.
- Undo restores the state from before the first change from the program's change history (no value = deletion). When there is no entry, because the setting was already like this, the program writes the Windows default (`original` = `2`) and warns that it doesn't know the state from before the change.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- Warning in the catalog: "Don't delete or move hidden files and folders you don't recognize. Programs keep their settings there."
- Note in the catalog: "The desktop and open folder windows show the change after you press F5."
- Not checked: whether, with a Microsoft account, sync or restoring a Windows backup brings this setting over from another computer.
- Not checked on Windows 11 24H2 and 25H2.

## VM test
Windows 11 26H2 (build 26300.10251), Home (Polish) and Pro (English), 2026-12-30: **Passed**. The program wrote the value and detected `Applied`, and undo restored the starting state, deliberately different from the Windows default. The administrator account stayed unchanged. The effect on screen after applying through the program: a new folder window showed the change right away, and the desktop after a File Explorer restart; after undo the view came back. Not checked for this item: whether the banner about changed settings appears after a manual change in Windows; this was checked only for `ux.taskbar-left` on Pro. The values described in "Observed effect" were written and undone by a script.

## Observed effect
- **Home** (Polish Windows) and **Pro** (English Windows), 2026-12-30, build 26300.10251. Method: three files (ordinary, hidden, hidden system) in a folder window from the accessibility tree, screenshots of the desktop.
- The same result on both: a new folder window shows the hidden file within a few seconds of the write, without restarting File Explorer. The desktop and a window opened earlier show it after you press F5. The hidden system file never appeared, and `ShowSuperHidden` didn't change.
- The setting stayed after a File Explorer restart, signing in again, a computer restart and 15 minutes of work with a network connection. After undo the hidden file disappears again.
