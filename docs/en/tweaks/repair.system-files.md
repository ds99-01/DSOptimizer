<!-- source: docs/tweaks/repair.system-files.md sha256: 244e1f52c8f4dec2904d14b5081e3181e8b27bcff43931c8cd27d5b653d648a5 -->

# repair.system-files – Check and repair system files

## Verdict for 26H2
In the program as an action, risk: safe ("Repairs" category, a long repair with a progress window). `DISM /Online /Cleanup-Image /RestoreHealth`, followed by `sfc /scannow` – the order from the MS documentation. On a healthy 26H2 Home and Pro VM both tools end with code 0, and the result can be read honestly from `CBS.log` (measured). The verdicts "repaired", "couldn't repair some files" and "repair waiting for a restart" are **not measured** (no deliberate damage to protected files on the VM) and are based on the MS documentation.

## What it changes
The program runs two Windows tools one after the other and reads their result:
1. When a `dism`, `sfc` or `cleanmgr` process is already running, it refuses (`Refused`): "The previous servicing operation is still in progress – try again in a moment." Nothing starts.
2. Step 1 of 2 "DISM": `%SystemRoot%\System32\dism.exe /Online /Cleanup-Image /RestoreHealth`, wait limit 45 min. The program never kills the tool, and it takes the progress in the window from the percentages in the tools' output.
3. DISM verdict from the exit code and the part of `%SystemRoot%\Logs\CBS\CBS.log` from this run: code 0 and `Total Detected Corruption` = 0 → healthy; > 0 and everything repaired → repaired; fewer repaired → error; code 0 without the summary block → "healthy or repaired". Code 3010 → restart. `0x800F081F`, `0x800F0906` → "the repair files weren't found – an internet connection (Windows Update) or installation media is needed". `0x800F0907` → "this computer's policies don't allow downloading the repair files from Windows Update. Ask the administrator". Any other code (including `0x800F0950`) → error with the code and the path `%SystemRoot%\Logs\DISM\dism.log`. After a DISM failure, SFC starts anyway.
4. Between the steps, "Stop" = a result with DISM only and the line "SFC skipped – stopped." (`NotConfirmed`, and after a DISM failure `Failed`; never `Executed`).
5. Step 2 of 2 "SFC": `%SystemRoot%\System32\sfc.exe /scannow`, wait limit 45 min. Before and after SFC the program reads the key `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending`.
6. SFC verdict from the `[SR]` markers in `CBS.log` from this run: `Cannot repair member file` → not everything repaired; `Repairing corrupted file … from store` / `Repaired file … by copying from backup` → repaired; a repair trace (these markers or `[SR] Repairing N components` with N > 0) together with a new `RebootPending` key → repair after a restart; `[SR] Verify complete` without a repair trace and code 0 → no violations; anything else (no markers, code ≠ 0) → ambiguous.
7. Overall result: `Executed` only when DISM is healthy, repaired or waiting for a restart, and SFC found no violations, repaired them or will finish the repair after a restart. A DISM error, a missing source or SFC "not everything" → `Failed`. SFC ambiguous → `NotConfirmed` with the `CBS.log` path. Code 3010 from DISM or an SFC repair after a restart = a result with a restart required.
8. Time limit: DISM after 45 min → `NotConfirmed` "DISM is still running in the background after 45 min – the program stopped waiting. You can check the result in %SystemRoot%\Logs\DISM\dism.log.", and SFC doesn't start. SFC after 45 min → `NotConfirmed` with the `CBS.log` path. The tool keeps working in the background, and the next long repair gets `Refused`.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457, pl-PL), 2026-10-22: DISM and SFC, exit codes, time, an ongoing servicing operation.
- DISM, the DISM → SFC order and the SFC messages: https://support.microsoft.com/en-us/topic/use-the-system-file-checker-tool-to-repair-missing-or-corrupted-system-files-79aa86cb-ca52-166a-92a3-966e85d4094e (accessed 2026-10-22, MS Support).
- The `CBS.log` summary block and the source-missing codes: https://learn.microsoft.com/en-us/troubleshoot/windows-server/installing-updates-features-roles/fix-windows-update-errors (KB 947821), https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/configure-a-windows-repair-source (accessed 2026-10-22, MS Learn).
- Code `0x800F0907` (a policy doesn't allow downloading from Windows Update): https://learn.microsoft.com/en-us/troubleshoot/windows-client/application-management/dotnet-framework-35-installation-error (KB 2734782, accessed 2026-12-28, MS Learn).
- `[SR]` markers: https://learn.microsoft.com/en-us/troubleshoot/windows-client/deployment/analyze-sfc-program-log-file-entries (KB 928228, accessed 2026-10-22, MS Learn).

## Defaults on a fresh 26H2
Component store healthy (`Total Detected Corruption: 0`), SFC without violations, the `RebootPending` key none – reading 2026-10-22, Home and Pro. The `dism`, `sfc`, `cleanmgr` processes don't run on an idle VM.

## Detection and undo
Not applicable: `kind=action` without detection and undo. The effect is confirmed by the exit codes and the part of `CBS.log` from this run (the DISM summary block and the SFC `[SR]` markers); without them the result is `NotConfirmed`, never "Done". The system file repair can't be undone – it restores the state from the component store.

## Risks and warnings
- `risk=safe`: DISM and SFC repair only from the component store and (DISM) Windows Update; they don't change settings. On a healthy system they only confirm that the files are fine.
- Time: usually 2–3 min on a VM, with Windows Update active DISM about 10 min, with real damage longer (not measured). Wait limit 45 min per tool; after it, the tool keeps working in the background.
- "Stop" works only between steps.
- Without an internet connection, DISM may report missing source files (not measured – a healthy store doesn't reach for a source).
- Known limitation: the program doesn't detect updates being installed by Windows Update (`TiWorker` is excluded – false alarms); a second servicing tool in that situation waits for the first one to finish (on the VM a second DISM and an SFC waited for the first one), so the repair takes longer, but doesn't break.
- Closing the program after the time limit doesn't interrupt DISM or SFC (measured – "VM test" section); not measured: DSOptimizer started by another program inside a Job Object with `KILL_ON_JOB_CLOSE`.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-23 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-23: `Executed`, code 0, no restart; Home 146.5 s (DISM 87 s, SFC 60 s), Pro 149 s (DISM 85 s, SFC 63 s). Message on both: "DISM: the component store is healthy – no corruption detected." and "SFC: didn't find any integrity violations in system files." An independent reading confirmed the DISM summary block and the `[SR]` markers of this run in `CBS.log`, and that `dism.exe` and `sfc.exe` were no longer running.
- Wait limit (separate measurement, 2026-10-23, Home and Pro): after the limit the program ends with the result `NotConfirmed` (code 4), and DISM and SFC keep working and end with code 0 with the full result in `CBS.log`.

## Observed effect
Method: running both tools the same way as the program does, saving their output and the new lines of `CBS.log` and `dism.log`, reading the processes every 5 s.
- **Home** (build 26300.9457), 2026-10-22: DISM `/RestoreHealth` without a network code 0 in 74.5 s, `CBS.log`: `Total Detected Corruption: 0`, `Operation result: 0x0`; SFC `/scannow` code 0 in 52.4 s, "Windows Resource Protection did not find any integrity violations.", without repair markers (`Repairing 0 components`). No restart needed (`RebootPending` none).
- **Pro** (build 26300.9457), 2026-10-22: DISM code 0 in 72.1 s, the same summary block; SFC code 0 in 53.9 s, the same markers.
- Repair of a corrupted file, "couldn't repair" and "repair waiting for a restart": **not measured** – markers from KB 928228, codes from KB 947821.
