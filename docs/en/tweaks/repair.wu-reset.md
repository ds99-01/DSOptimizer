<!-- source: docs/tweaks/repair.wu-reset.md sha256: 05b8395f5e818f63a9fb82d047aac390f0a10a1f944e3a52f63e4e46bdcb5502 -->

# repair.wu-reset – Reset Windows Update

## Verdict for 26H2
In the program as an action, risk: caution ("Repairs" category). On 26H2 Home and Pro the Windows Update services can be stopped and restored, both working folders (`SoftwareDistribution`, `catroot2`) can be moved, and Windows creates new ones right away. The effect is visible in Settings (update history cleared, updates download again and install). It may help when updates are stuck or end with an error because of a corrupted database or downloaded files.

## What it changes
1. Reading the services `wuauserv`, `bits`, `cryptsvc`. A missing service = skipped with a warning; access denied or a read error = `Failed` "… Nothing was changed." before any changes.
2. Stopping the running ones, with a 30 s limit each: `wuauserv`, `bits`, and `cryptsvc` together with its running dependent services (on a fresh 26H2: `AppIDSvc` and the `applockerfltr` driver). `UsoSvc` and `msiserver` aren't stopped, because they don't hold either folder. A stop failure = the stopped services are started again and `Failed` "Couldn't stop service <name>: … Nothing was changed."
3. Renaming `%SystemRoot%\SoftwareDistribution`, then `%SystemRoot%\System32\catroot2` to `<folder>.dso-<yyyyMMdd-HHmmss>`. A missing folder = step skipped with a note (on a fresh Home, `SoftwareDistribution` doesn't exist until `wuauserv` starts). A failure with the second folder = the first one is undone, the services are restored, and `Failed` with the name of the blocking folder. When undoing fails too, the result says what the folder is now named and how to restore it manually, and that the next reset will delete that copy as an older one.
4. Starting the stopped services in reverse order. A service that isn't running after the start = `Failed` with an entry in "Not restored".
5. Reading the policies (without changes): `WUServer`, `WUStatusServer`, `DisableWindowsUpdateAccess`, `SetDisableUXWUAccess` in `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` and `NoAutoUpdate`, `UseWUServer` in the `AU` subkey. Existing ones go into the result as "Policy: <name> = <value>" with the note "They may be the cause of the problem; the item "Reset Windows Update and remove blocks" removes them (with a backup)."
6. Verification: the services that were running before the reset are running, and the copies from this run exist. A mismatch = `Failed` with a list. Success = `Executed` with the list of steps, the paths of the copies and a warning about the update history.
7. Only after success: deleting older copies next to the original (only names matching the pattern `<folder>.dso-yyyyMMdd-HHmmss[-N]`); only the newest one stays. A deletion failure = a warning.

Services protected by the system (`msiserver`, `WaaSMedicSvc`, `DoSvc`) are never changed; the result mentions one of them only when it's disabled (`Disabled`).

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22 (Home without a network, Pro with a network): stopping services and moving folders, `catroot2` together with dependent services, the update history after a reset (with a network on Pro only).
- The MS documentation (the pages about resetting Windows Update components) was not checked; the evidence is the VM test described below.

## Defaults on a fresh 26H2
Reading 2026-10-22 (Home and Pro): `wuauserv` Manual, `bits` AutomaticDelayed, `cryptsvc` Automatic, `UsoSvc` AutomaticDelayed, `msiserver` Manual, `WaaSMedicSvc` Manual; `DoSvc` Home Manual, Pro AutomaticDelayed. Dependents of `cryptsvc`: running `AppIDSvc` and the `applockerfltr` driver, not running `IsolationSession`, `IsoEnvBroker`. `SoftwareDistribution` on a fresh Home: none (created when `wuauserv` starts), on Pro it exists. Windows Update policies: key missing.

## Detection and undo
Not applicable: `kind=action` has no detection or undo. Trace: the log file and the result with the list of steps. The old folders stay as `.dso-*` copies (paths in the result), so going back manually is possible with the services stopped.

## Risks and warnings
- `risk=caution`: for a few seconds it stops the Windows Update and BITS services and Cryptographic Services (with their dependents); for the duration of the reset (about 1 s) AppLocker doesn't enforce rules – irrelevant on a private computer without AppLocker.
- Update history in Settings will be cleared (only Microsoft Defender definition entries may stay); updates will download again.
- The folder copies stay next to the original (only the newest one); paths in the result.
- Windows Update policies are only listed, not changed (`repair.wu-reset-full` removes them).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-22, Home and Pro: `Executed`. The services `wuauserv`, `bits`, `cryptsvc` and the dependents returned to their state from before the reset, the folders got the names `.dso-<timestamp>`, and an older copy prepared by the test was deleted.

## Observed effect
Method: a VM test: stopping the services, checking which processes hold the two folders, renaming the folders, reading the files after the services start, the update history from the API and from the Settings page.
- **Home** (build 26300.9457, no network), 2026-10-22: `cryptsvc` stops only together with the running `AppIDSvc` and `applockerfltr`; all three in about 0.5 s, after which `catroot2` can be moved. After the services start, the new `catroot2` is there right away, and all services return to their previous state. History without a network: empty before and after.
- **Pro** (build 26300.9457), 2026-10-22: stopping and moving the same as Home; the new `SoftwareDistribution` is there right after `wuauserv` starts. With a network: before the reset 2 history entries (a driver + Defender definitions); after the reset the history API returns 0, the driver entry disappears in Settings, "Aktualizacje definicji (1)" (Definition updates (1)) stays. After the network was connected, Windows Update installed 2 updates on its own, the Windows Update page without errors.
