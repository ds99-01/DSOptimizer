<!-- source: docs/tweaks/tools.restart-explorer.md sha256: 56de84ca7fadb71b61c81f9b449a876ed52769b6322215fdaeb8e6acf8452133 -->

# tools.restart-explorer – Restart the taskbar and File Explorer

## Verdict for 26H2
In the program as an action, risk: safe (alias from the previous version `tool_restart_explorer`). On 26H2 Home and Pro VMs, after the shell is stopped with `Stop-Process -Force`, Windows (winlogon) restarts it by itself in no more than 1.42 s, with the user's ordinary rights (token `Limited`). The previous version started `explorer.exe` itself and got a File Explorer with administrator rights.

## What it changes
It doesn't write the registry, services or files. It stops the File Explorer shell of the signed-in user in that user's session and checks whether a new one has come back:
1. Reading `AutoRestartShell` in `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon` (64-bit view). The value must be a DWORD equal to 1; another or a missing value = `Failed` ("AutoRestartShell = … – winlogon won't restart File Explorer; nothing was stopped"). The action never writes this value.
2. Selecting the signed-in user's `explorer.exe` processes whose command line has no `/factory`. The `explorer.exe /factory,{…} -Embedding` processes are window hosts, not the shell: stopping them doesn't bring anything back, so they are never stopped. No shell, or shells in several sessions = `Failed` without stopping anything.
3. `Stop-Process -Force` on all shells found. Usually there is one; stopping several is a safeguard, not a measured scenario.
4. Waiting up to 10 s for a new shell of the same user in the same session. Found = `Executed`. Not found = `Failed` with Microsoft's instruction "Task Manager > Run new task > explorer.exe" (this is a manual step; the program doesn't start anything).

When the program can't determine the signed-in user, the action refuses and advises starting DSOptimizer again in that user's session, and if there is no taskbar, first `explorer.exe` from Task Manager. The script never starts `explorer.exe` itself, because that is exactly how the File Explorer with administrator rights came about in the previous version. `taskkill` isn't used (it wasn't measured on the shell).

## Sources
- MS archive (Windows Server 2003 Technical Reference, "AutoRestartShell: Core Services", ms.date 2009-10-08, `is_archived`), accessed 2026-10-19: https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-server-2003/cc776814(v=ws.10) – key `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon`, `REG_DWORD`, range 0 or 1, default 1: "Specifies whether the Windows user interface (typically, Explorer.exe) restarts automatically if it stops unexpectedly."; 0 – the user has to start the interface themselves (Task Manager > File > Run new task). This applies to Windows Server 2003; there is no MS Learn page for Windows 11/26H2, so the effect on 26H2 relies on the VM reading below.
- Reading from 26H2 VMs (build 26300.9457), Home and Pro, 2026-10-19:
  - `AutoRestartShell` = DWORD 1 (Home and Pro); the "missing value" case didn't occur, and the behavior with a missing value wasn't measured (hence the conservative `Failed`).
  - `Stop-Process -Force` on the user's shell: new shell after 136–1,416 ms (a reading every 500 ms), the same session and user, token `Limited` (not elevated).
  - Besides the shell, several `C:\Windows\explorer.exe /factory,{5BD95610-9434-43C2-886C-57852CC8A120} -Embedding` processes run. Choosing "the oldest process" failed in a run, and stopping a `/factory` process didn't bring the shell back – that's why the criterion is a command line without `/factory`.
  - The way of the previous version (`Start-Process C:\Windows\explorer.exe` from an administrator process): outside the user session a separate, elevated File Explorer of the Administrator appeared; in the user's session the started process ends with code 1 and hands the window over to the existing shell.

## Defaults on a fresh 26H2
`AutoRestartShell` = 1 (DWORD) in `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon` on 26H2 Home and Pro VMs (read 2026-10-19). User shell: one `C:\Windows\Explorer.EXE` process in the user's session, with `/factory` processes beside it.

## Detection and undo
Not applicable: `kind=action` has no detection or undo (nothing is written). The evidence of the effect is a new shell (a new process) of the same account in the same session, checked in the script; exit code 0 without it isn't possible.

## Risks and warnings
- `risk=safe`: it writes nothing; the side effects are that File Explorer windows hosted in the shell may close (copy operations in them interrupted; `CabinetWClass` windows are sometimes in `/factory` processes, which the action doesn't stop) and that the taskbar and desktop disappear for a few seconds (measured at up to about 1.4 s).
- The action doesn't change `AutoRestartShell`; with value 0 or a missing value it refuses to stop anything (an empty desktop with no automatic return would be worse than no action).
- On the VM the restarted shell has the user account's `Limited` token, so the item doesn't need a warning about administrator rights.
- A manual "End task" in Task Manager on "Windows Explorer" did NOT bring the desktop back (a manual click, 2026-10-19, Pro VM). This is a different mechanism from the `Stop-Process -Force` used in the action; the cause wasn't found, so this description doesn't promise a return after ending it by hand from Task Manager. When the shell doesn't come back (also after the action): Task Manager > Run new task > `explorer.exe`.
- On slower hardware the return may take longer than the 10 s limit: the action then reports `Failed`, although the shell may come back a moment later (the message with the instruction softens this).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-19, Home and Pro: `Executed`, and an independent reading found a new shell process of the same user in the same session.
- Separate measurement in the user session, 2026-10-19: after `Stop-Process -Force` a new shell within max. 1.42 s, token `Limited`.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session): after confirmation the action succeeded, the taskbar and desktop came back, and the program window stayed.
- **Not checked:** clicking this item in the program on Home or on Polish Windows, so the return of the taskbar and desktop on the screen isn't confirmed there either. The automated test sees only the shell process, not the screen.
