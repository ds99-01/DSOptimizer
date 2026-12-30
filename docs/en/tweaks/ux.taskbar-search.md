<!-- source: docs/tweaks/ux.taskbar-search.md sha256: 6ea3776f1f6d0121375f2a1a7c313790676562656ee0c0f505ccb12182110c77 -->

# ux.taskbar-search – Hide search on the taskbar

## Verdict for 26H2
In the program as a setting, risk: safe. On Windows 11 26H2 (Home and Pro) one registry value gives a visible effect (section "Observed effect"). The item is manual: `suggested=false`. No Microsoft documentation was found for this value.

## What it changes
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Search`, value `SearchboxTaskbarMode`, **DWord**, set to `0` (`0` hides it, `1` icon, `2` box, `3` icon with a label); `scope=user`, which means the signed-in user's setting.
- The program doesn't write `SearchboxTaskbarModeCache` or the `ConfigureSearchOnTaskbarMode` policy.
- Without the search box there's more room for programs on the taskbar.

## Sources
- No Microsoft documentation found for this value; the proof is the test (section "Observed effect").
- https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-search – Microsoft, accessed 2026-12-30: the `ConfigureSearchOnTaskbarMode` policy. Rejected: it works on Pro and higher, blocks the choice in Settings and uses different numbers (`2` icon with a label, `3` box).
- https://support.microsoft.com/en-us/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec – Microsoft, accessed 2026-12-30 (text from search results): the Win+S shortcut opens search.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, as of 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, as of 2026-12-29) and unattend-generator (https://github.com/cschneegans/unattend-generator): the same value name and type. A hint, not proof of the effect.
- Test on Windows 11 Pro 26H2 (build 26300.9457) in English and Polish, 2026-11-12 and 2026-11-13: the value written by a script in a running session, the effect visible in screenshots without restarting File Explorer.

## Defaults on a fresh 26H2
Read on 2026-12-30 on the account used for the measurement and on a new account about 2 minutes after its first sign-in, build 26300.10251, Home (Polish) and Pro (English), the same on both: `SearchboxTaskbarMode` = **DWORD 2** (search box), `SearchboxTaskbarModeCache` = **DWORD 1**.

## Detection and undo
- Detection: `SearchboxTaskbarMode` = DWORD 0 -> `Applied`; no value, another value or another type -> `NotApplied`.
- Undo restores the state from before the first change from the program's change history (no value = deletion). When there is no entry, because the setting was already like this, the program writes the Windows default (`original` = `2`) and warns that it doesn't know the state from before the change.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- No warnings in the catalog.
- Not checked: the taskbar on a side edge of the screen, multiple monitors, and Windows 11 24H2 and 25H2.

## VM test
Windows 11 26H2 (build 26300.10251), Home (Polish) and Pro (English), 2026-12-30: **Passed**. The program wrote the value and detected `Applied`, and undo restored the starting state, deliberately different from the Windows default. The administrator account stayed unchanged. The effect on screen after applying through the program was visible right away, after a File Explorer restart and after signing in again, and after undo the view came back. Not checked for this item: whether the banner about changed settings appears after a manual change in Windows; this was checked only for `ux.taskbar-left` on Pro. The values described in "Observed effect" were written and undone by a script.

## Observed effect
- **Home** (Polish Windows) and **Pro** (English Windows), 2026-12-30, build 26300.10251. Method: the taskbar buttons and their position from the accessibility tree, screenshots.
- The same result on both: the search box disappears within a few seconds of the write, without restarting File Explorer and without changing `SearchboxTaskbarModeCache`. Win+S and typing in Start still search.
- The setting stayed after a File Explorer restart, signing in again, a computer restart and 15 minutes of work with a network connection. After undo the box comes back.
