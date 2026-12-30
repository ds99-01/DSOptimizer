<!-- source: docs/tweaks/ux.taskbar-left.md sha256: b2fce99fe662e3ef496bfdde33a021d2e58d0b2a0764999b280106631b0358e9 -->

# ux.taskbar-left – Align taskbar icons to the left

## Verdict for 26H2
In the program as a setting, risk: safe. On Windows 11 26H2 (Home and Pro) one registry value gives a visible effect (section "Observed effect"). The item is manual: `suggested=false`. Microsoft gives the registry value name (section "Sources"); the test confirms the effect.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced`, value `TaskbarAl`, **DWord**, set to `0` (`0` aligns to the left, `1` to the center); `scope=user`, which means the signed-in user's setting.
- The item changes only the alignment of the icons. Moving the whole taskbar to another edge of the screen is a separate Windows option.

## Sources
- https://learn.microsoft.com/en-us/windows/apps/develop/settings/settings-windows-11 – Microsoft, accessed 2026-12-30: the description of Windows backup settings gives the value `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarAl` (0 left, 1 center). The table below it lists another name, `SystemSettings_DesktopTaskbar_Al`, and the REG_SZ type; the measurement showed a DWORD in this value.
- https://support.microsoft.com/en-us/servicing/os/windows-11/2026/08/kb5120998-windows-11-24h2-25h2-update – Microsoft, 2026-08-27, accessed 2026-12-30: the taskbar on any edge of the screen as a separate option, rolled out gradually.
- https://blogs.windows.com/windows-insider/2026/05/15/improving-windows-quality-making-taskbar-and-start-more-personal/ – Microsoft, 2026-05-15, accessed 2026-12-30: with the taskbar on a side of the screen, the alignment options are top and center.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, as of 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, as of 2026-12-29) and unattend-generator (https://github.com/cschneegans/unattend-generator): the same value name and type. A hint, not proof of the effect.
- Test on Windows 11 Pro 26H2 (build 26300.9457) in English and Polish, 2026-11-12 and 2026-11-13: the value written by a script in a running session, the effect visible in screenshots without restarting File Explorer.

## Defaults on a fresh 26H2
Read on 2026-12-30 on the account used for the measurement and on a new account about 2 minutes after its first sign-in, build 26300.10251, Home (Polish) and Pro (English), the same on both: `TaskbarAl` **no value**. Opening File Explorer and the taskbar page in Settings doesn't create it.

## Detection and undo
- Detection: `TaskbarAl` = DWORD 0 -> `Applied`; no value, another value or another type -> `NotApplied`.
- Undo restores the state from before the first change from the program's change history (no value = deletion). When there is no entry, because the setting was already like this, the program deletes the value (`original` = `<RemoveEntry>`) and warns that it doesn't know the state from before the change.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- No warnings in the catalog. Note in the catalog: "The widgets button moves to the right side of the taskbar."
- Not checked: whether, with a Microsoft account, sync or restoring a Windows backup brings this setting over from another computer.
- Not checked: the taskbar on a side edge of the screen, multiple monitors, and Windows 11 24H2 and 25H2.

## VM test
Windows 11 26H2 (build 26300.10251), Home (Polish) and Pro (English), 2026-12-30: **Passed**. The program wrote the value and detected `Applied`, and undo restored the starting state, deliberately different from the Windows default. The administrator account stayed unchanged. The effect on screen after applying through the program was visible right away, after a File Explorer restart and after signing in again, and after undo the view came back. The banner about changed settings was checked on Pro: after switching back to center by hand in Settings, the program showed the banner on start, "Undo" in "Change history" closed the entry without errors, the icons stayed centered, and on the next start there was no banner. Not checked on Home. The values described in "Observed effect" were written and undone by a script.

## Observed effect
- **Home** (Polish Windows) and **Pro** (English Windows), 2026-12-30, build 26300.10251. Method: the taskbar buttons and their position from the accessibility tree, screenshots.
- The same result on both: the Start button and icons move to the left within a few seconds of the write, without restarting File Explorer. Before the change opening five programs moved the Start button by about 40 px, after the change it stayed in place. The widgets button moved from the left side of the taskbar to the right side.
- The setting stayed after a File Explorer restart, signing in again, a computer restart and 15 minutes of work with a network connection. After undo the icons return to the center.
