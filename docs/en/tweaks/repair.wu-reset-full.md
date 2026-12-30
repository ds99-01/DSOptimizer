<!-- source: docs/tweaks/repair.wu-reset-full.md sha256: 2b83fe69dce0a9ac5aaba81a92bba7344f49312c7934aee4e17403d710cc4763 -->

# repair.wu-reset-full – Reset Windows Update and remove blocks

## Verdict for 26H2
In the program as an action, risk: experimental ("Repairs" category). Everything from `repair.wu-reset` plus exporting and removing the Windows Update policies and restoring the startup types of the WU services to the values of a fresh 26H2. On Pro, the full set of test policies makes Settings say that your organization manages the Windows Update settings, with an inactive button, and after the key is removed the message disappears.

## What it changes
Steps on top of `repair.wu-reset`:
1. First the refusal: the computer is in a domain → `Refused` "The computer is joined to a domain: Windows Update policies are set by the domain administrator."; this can't be determined → `Refused` "Couldn't check whether the computer is joined to a domain." Nothing is changed.
2. Backup of the policies, before any change: when the key `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` exists – `%SystemRoot%\System32\reg.exe export "<key>" "<backups>\wu-policies-<yyyyMMdd-HHmmss>.reg" /y` (together with the `AU` subkey) and a check that the file isn't empty. `<backups>` = `%ProgramData%\DSOptimizer\backups`. An unreadable key, a failed export, an empty file or an inaccessible backup folder → `Failed` "… the policies stay unchanged. Nothing was changed." Key missing → no file, the line "No Windows Update policies."
3. Stopping the services and renaming the folders as in `repair.wu-reset` (all or nothing). When this stage fails, the policies stay, and the `.reg` file stays in `<backups>` (path in the result).
4. Removing the policy key with its subkeys, only when the backup was created, with verification. A deletion failure or the key still existing → `Failed` (after the services are restored) with the backup path and the hint `reg import "<file>"`.
5. Starting the services as in `repair.wu-reset`.
6. Startup types (only when everything above succeeded): the previous types are written to `<backups>\wu-services-<yyyyMMdd-HHmmss>.txt` with the `sc.exe config` hint, then a type is changed only where it differs from the table below, with verification. A failed write of the backup = a warning and the startup types unchanged; a refused change or a mismatch on reading = a warning with the service name, without failing the whole repair.
7. A fixed warning in the result: "On a computer managed by Intune/MDM, the removed policies may come back at the next sync." (the program doesn't detect MDM).

The run may stop after the policies are removed but before the startup types are changed (there was no folder to move, or the services couldn't be restarted). The result is then `Failed` with the sentences "Windows Update policies have already been removed (backup: <file>; to restore: reg import "<file>")." (only when there were policies and they were removed) and "Service startup types weren't changed."

Table of startup types (the same on Home and Pro):

| Service | Startup type after the reset |
|---|---|
| `wuauserv` | Manual |
| `bits` | AutomaticDelayed |
| `cryptsvc` | Automatic |
| `UsoSvc` | AutomaticDelayed |

`msiserver`, `WaaSMedicSvc` and `DoSvc` are never changed: writing the startup type ends with refusal 5 even for the Administrator (measurement), and `DoSvc` has different values on Home and Pro. The result mentions one of them only when it's disabled (`Disabled`). The program doesn't register DLLs (`regsvr32`) and doesn't use modules from outside the system.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22: default service start types (Home and Pro; `DoSvc` differs between editions), the update history after a reset (Pro with a network) and the policies (test write, the Settings view with all of them and with each one separately, `reg export`/`delete`/`import`).
- The MS documentation (the Windows Update policy pages) was not checked; the evidence is the VM test described below. The effect of the policies on the search for updates itself (offline) was not measured, so the description doesn't promise that every value blocks updates.

## Defaults on a fresh 26H2
Reading 2026-10-22: the key `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` – none (Home and Pro). Startup types: as in the table above (Home and Pro), `msiserver` Manual, `WaaSMedicSvc` Manual, `DoSvc` Home Manual / Pro AutomaticDelayed. `PartOfDomain` = False on both VMs.

## Detection and undo
Not applicable: `kind=action` without detection and undo. Going back manually: `reg import "<backups>\wu-policies-<timestamp>.reg"` (measurement: restores both keys 1:1) and the startup types from `wu-services-<timestamp>.txt` (`sc.exe config <name> start= …`). The paths of both files are in the result.

## Risks and warnings
- `risk=experimental`: removes settings that block or delay updates, which the owner or another "optimizing" tool may have set on purpose; `.reg` backup in `%ProgramData%\DSOptimizer\backups`.
- Changes the startup types of `wuauserv`, `bits`, `cryptsvc`, `UsoSvc` to the values of a fresh 26H2; the previous ones are in a text file next to the backup.
- Refuses in a domain; on a computer with Intune/MDM the policies may come back at the sync.
- All warnings of `repair.wu-reset` (update history, services stopped for a moment with their dependents, `.dso-*` folder copies).
- Update history in Settings will be cleared (only Microsoft Defender definition entries may stay); updates will download again.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-22, Home and Pro (the test wrote 6 policies and disabled `UsoSvc`): `Executed`. The `.reg` backup contains the written policies, the policy key is removed, the startup types are as in the table above, `wuauserv`, `bits` and `cryptsvc` are running.
- One failure in the first run, Home: `bits` didn't start again, and the program reported `Failed` "Couldn't restart services: bits." The cause wasn't found: in 5 further attempts and in 2 further runs `bits` started; to be watched.

## Observed effect
Method: a VM test: writing 6 policies (`WUServer`, `WUStatusServer`, `DisableWindowsUpdateAccess`, `SetDisableUXWUAccess`, `AU\NoAutoUpdate`, `AU\UseWUServer`; test server `http://dso-wsus.invalid:8530`) together and each one separately, the view of the Windows Update page in Settings, `reg export` / `reg delete` / `reg import` with a comparison of the values, changing the startup type of each service.
- **Home** (build 26300.9457), 2026-10-22: 6 policies together and each one separately – no message in Settings, "Sprawdź aktualizacje" (Check for updates) active (no effect visible in the window; the effect on an offline search for updates can't be measured). `reg export` of the key also writes `AU` (one file), `reg delete` removes everything, `reg import` restores 1:1. The startup type can be changed for `wuauserv`, `bits`, `cryptsvc`, `UsoSvc`; for `msiserver`, `WaaSMedicSvc`, `DoSvc` refusal 5. Reset of the services and folders as in `repair.wu-reset`.
- **Pro** (build 26300.9457), 2026-10-22: 6 policies together → "Ustawieniami usługi Windows Update zarządza Twoja organizacja." (Your organization manages the Windows Update settings.) and an inactive button; separately, only `SetDisableUXWUAccess` gives the message and the block, the other 5 have no visible effect. After the key is removed the message disappears, `reg import` restores the state 1:1. Startup types as on Home. Reset of the services and folders and the update history as in `repair.wu-reset`.
