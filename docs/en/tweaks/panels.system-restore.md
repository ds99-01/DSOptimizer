<!-- source: docs/tweaks/panels.system-restore.md sha256: 44fae0313fcd3012b0bc352775474a8fc53789bfedb50c97653c5dec024d4389 -->

# panels.system-restore – System Restore

## Verdict for 26H2
In the program as a system panel, risk: safe. On the 26H2 Home and Pro VMs the command opens the classic System Restore window, not Settings. The item only starts a program and changes nothing.

## What it changes
Nothing: `kind=panel` opens a window and doesn't write to the registry, services or files. `launch` field: `file` = `rstrui.exe`, `arguments` = empty.
The launcher starts `C:\Windows\System32\rstrui.exe` through CreateProcess (the file only from System32, never from the current directory or `PATH`), outside the scripts' Job Object and without waiting for the window.
Side effect (measured on the VM, Home and Pro): starting `rstrui.exe` is accompanied by the start of the `wbengine.exe` service (Block Level Backup Engine). The wizard also opens when System Protection is off and there are no restore points.

## Sources
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelRestore = "Windows Restore", `InvokeScript`: `rstrui.exe`. A hint for the list and the command, not evidence of the effect – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Microsoft Learn: no page with a canonical name or command for this item in Windows 11 (only WinUtil gives a name); in general, MS only confirms that Control Panel exists for compatibility and that some settings are moving to Settings: https://support.microsoft.com/en-us/windows/system-configuration-tools-in-windows-f8a49657-b038-43b8-82d3-28bea0c5666b
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19: the System Restore window (`#32770`) in `rstrui.exe` (elevated). The wizard also opens when System Protection is off: on the VM `RestorePointCount` = 0, `SRInitDone` = 1, `RPSessionInterval` = 0 (Home and Pro); consistent with a visual check.

## Defaults on a fresh 26H2
Not applicable: the item doesn't read or write any settings. The system state after running it is the window's process and the `wbengine.exe` service (VM reading, 2026-10-19, above).

## Detection and undo
Not applicable: `kind=panel` has no detection and no undo. `Executed` only means that the process started; the program doesn't check whether the window appeared.

## Risks and warnings
- `risk=safe`: the item changes nothing in the system; you close the window yourself (DSOptimizer doesn't wait for it and doesn't close it).
- Just starting the wizard also starts `wbengine.exe` (measured in the VM). The wizard can restore the system to a restore point – that is the user's decision in the open window, not this item's.
- The window was checked on Polish and English Windows; with other regional settings the title may differ.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro:
- Automated test, 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. After the item was run, `rstrui.exe` was running. This proves that the process started, not that the window appeared.
- Separate measurement in the signed-in user's session, 2026-10-19 (Polish Windows): the command opened the "Przywracanie systemu" (System Restore) window, the same on Home and Pro. After the wizard starts, the `wbengine.exe` service stays running until the VM is restored.
- Manual attempt with Win+R, 2026-10-19 (Pro): `rstrui.exe` opens the restore wizard even though System Protection is off. The program starts this file with the full path from System32, so this attempt confirms the panel, not the program's exact command.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): the "System Restore" window opened (`rstrui.exe`).

The automated test confirmed that the program starts the right command, while the separate measurement and the click in the program confirmed that the window opens. Clicking this item in the program was not checked on Home or on Polish Windows.
