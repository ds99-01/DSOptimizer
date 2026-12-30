<!-- source: docs/tweaks/ux.file-extensions.md sha256: d5d89c1ea511c7c58d59e515dd880db98386b1633e2c890684d4c93d8fafadf4 -->

# ux.file-extensions – Show file name extensions

## Verdict for 26H2
In the program as a setting, risk: safe. On Windows 11 26H2 (Home and Pro) one registry value gives a visible effect (section "Observed effect"). The item is manual: `suggested=false`.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, value `HideFileExt`, **DWord**, set to `0` (`0` shows extensions, `1` hides them); `scope=user`, which means the signed-in user's setting.
- The extension is the ending of the name after the dot. It shows the file type, and Windows uses it to choose the program that opens the file.

## Sources
- Definition in Windows Folder Options: `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Advanced\Folder\HideFileExt` (`0` shows, `1` hides, default `1`), read 2026-12-30, build 26300.10251.
- https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows – Microsoft, accessed 2026-12-30: showing extensions in File Explorer; no registry value name.
- https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/common-file-name-extensions-in-windows – Microsoft, accessed 2026-12-30: what a file name extension is for.
- https://attack.mitre.org/techniques/T1036/007/ – MITRE ATT&CK, accessed 2026-12-30: double extensions (a program posing as a document) and the advice to turn off hiding extensions.
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-common – Microsoft, accessed 2026-12-30: File Explorer settings among the data covered by Windows backup; no registry value names.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, as of 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, as of 2026-12-29) and unattend-generator (https://github.com/cschneegans/unattend-generator): the same value name and type. A hint, not proof of the effect.
- Test on Windows 11 Pro 26H2 (build 26300.9457) in English and Polish, 2026-11-12 and 2026-11-13: the value written by a script in a running session, the effect visible in screenshots without restarting File Explorer.

## Defaults on a fresh 26H2
Read on 2026-12-30 on the account used for the measurement and on a new account about 2 minutes after its first sign-in, build 26300.10251, Home (Polish) and Pro (English), the same on both: `HideFileExt` = **DWORD 1**.

## Detection and undo
- Detection: `HideFileExt` = DWORD 0 -> `Applied`; no value, another value or another type -> `NotApplied`.
- Undo restores the state from before the first change from the program's change history (no value = deletion). When there is no entry, because the setting was already like this, the program writes the Windows default (`original` = `1`) and warns that it doesn't know the state from before the change.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- Warning in the catalog: "When you rename a file, keep the part after the dot, or Windows won't know which program opens it."
- Note in the catalog: "The desktop and open folder windows show the change after you press F5."
- Not checked: whether, with a Microsoft account, sync or restoring a Windows backup brings this setting over from another computer.
- Not checked on Windows 11 24H2 and 25H2.

## VM test
Windows 11 26H2 (build 26300.10251), Home (Polish) and Pro (English), 2026-12-30: **Passed**. The program wrote the value and detected `Applied`, and undo restored the starting state, deliberately different from the Windows default. The administrator account stayed unchanged. The effect on screen after applying through the program: a new folder window showed the change right away, and the desktop after a File Explorer restart; after undo the view came back. Not checked for this item: whether the banner about changed settings appears after a manual change in Windows; this was checked only for `ux.taskbar-left` on Pro. The values described in "Observed effect" were written and undone by a script.

## Observed effect
- **Home** (Polish Windows) and **Pro** (English Windows), 2026-12-30, build 26300.10251. Method: file names in a folder window from the accessibility tree, screenshots of the desktop.
- The same result on both: a new folder window shows `zwykly.txt` instead of `zwykly` within a few seconds of the write, without restarting File Explorer. The desktop and a window opened earlier show the change after you press F5.
- The setting stayed after a File Explorer restart, signing in again, a computer restart and 15 minutes of work with a network connection. After undo the extension is hidden again: in a new window right away, in one opened earlier and on the desktop after F5.
