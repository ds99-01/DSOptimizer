<!-- source: docs/tweaks/panels.visual-effects.md sha256: 74dbc5d0d20ed93f30366cf820f4b9a89a0435402f423533c04cc2ff54b02337 -->

# panels.visual-effects – Visual effects (Performance Options)

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic Performance Options window, not Settings. The item only starts a program and changes nothing.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `SystemPropertiesPerformance.exe`, `arguments` = empty.
The launcher starts `C:\Windows\System32\SystemPropertiesPerformance.exe` through CreateProcess (the file only from System32, never from the current directory or `PATH`), outside the scripts' Job Object and without waiting for the window.

Rejected variants:
- `control.exe sysdm.cpl,,3` (previous version of the program): `control.exe` exits with code 1, and the window belongs to `SystemPropertiesAdvanced.exe` (title "System Properties", `#32770`) – this is the System Properties window, not Performance Options. The Advanced tab is an inference from the process name (MS calls `SystemPropertiesAdvanced.exe` "Advanced system properties"). In this variant, visual effects are one click further away, so the variant is dropped for this item.

## Sources
- WinUtil: no row for this item. The previous version of the program used `control.exe sysdm.cpl,,3` (rejected, see above).
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS "Executing Control Panel Items" (accessed 2026-10-19): "Performance: %windir%\system32\SystemPropertiesPerformance.exe".
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19: the Performance Options window from the `SystemPropertiesPerformance.exe` process (elevated). The automation didn't read the effect switches; according to a visual check in the VM (2026-10-19), the window shows "Visual Effects".

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The only system state after running it is the window's process (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- Windows shows only one of the System Properties and Performance Options windows at a time. When System Properties is open, the Performance Options window doesn't appear; this direction was checked by starting it directly, not from the program. In the opposite order, clicked in the program, the program reported that the item was run, but no new window appeared; after Performance Options was closed, System Properties opened normally. Measured on 2026-12-30 on Pro, English Windows, build 26300.10251.
- The window was checked on Polish and English Windows; with other regional settings the title may differ.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `SystemPropertiesPerformance.exe` was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Opcje wydajności" (Performance Options) window, the same on Home and Pro.
- Manual attempt with Win+R, 2026-10-19 (Pro): `SystemPropertiesPerformance.exe` opens the window with the "Efekty wizualne" (Visual Effects) tab. The program starts this file with the full path from System32, so this attempt confirms the panel, not the program's exact command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "Performance Options" window opened (`SystemPropertiesPerformance.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
