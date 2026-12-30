<!-- source: docs/tweaks/perf.sysmain.md sha256: 04ce0a67ba8a86e987e99882a2647ce4b74ee34a70be557cc85e3c6772423353 -->

# perf.sysmain – Turn off the SysMain service (Superfetch)

## Verdict for 26H2
In the program as a setting, risk: experimental. The mechanism (service startup type plus stopping) is ordinary and fully reversible, but Microsoft doesn't give any effect or benefit of turning it off ("No guidance"). The description and warnings don't promise a speed-up; whether the item makes sense is up to the user.

## What it changes
- Service `SysMain` (display name "Superfetch"): startup type `Automatic` -> `Disabled`, and the running service is stopped (`services[]`: `{ name: "SysMain", startType: "Disabled", stop: true, original: "Automatic" }`). `scope=machine`, services API in C# (`ChangeServiceConfig`), without a script and without the tweak writing to the registry.
- No `requiresReboot`: the startup type change and the stop take effect right away (on the VM the stop went through without a restart). The state after a restart wasn't checked.
- The engine stops the service without forcing it. When the stop is refused (dependent services are running or the time ran out), apply fails and the startup type goes back to the previous one (`FailedRolledBack`). On a fresh VM SysMain has no dependent services, so this path is covered only by a unit test, without the real service. When the time runs out, the service is usually in the `StopPending` state, so restoring the startup type will succeed, but starting the service again will usually fail, and the result is more likely `FailedRollbackIncomplete` than `FailedRolledBack` (not checked on a VM).

## Sources
- https://learn.microsoft.com/en-us/windows-server/security/windows-services/security-guidelines-for-disabling-system-services-in-windows-server – MS (Windows Server 2016), accessed 2026-10-18 (updated_at 2026-02-16): "Superfetch" table, service SysMain, description "Maintains and improves system performance over time.", startup type Manual, recommendation "No guidance". This is server documentation; for a 26H2 client MS gives neither the startup type nor the effects.
- https://learn.microsoft.com/en-us/answers/questions/3827250/how-to-disable-sysmain – MS Q&A (community answer from 2021-09-01, not MS documentation), accessed 2026-10-18: only confirms that changing the startup type through the service manager is the usual way. The same thread reports that the value edited in the registry "went back to 3"; not confirmed by MS.
- A search of MS domains (learn, support, techcommunity) didn't return an MS page about SysMain on the client.
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Reading from the Home and Pro VMs (build 26300.9457), 2026-10-18 (Home = Pro):
- `Win32_Service`: `StartMode` = **Auto**, `State` = **Running**, `DelayedAutoStart` = **false**; registry `Services\SysMain\Start` = **DWORD 2**, no `DelayedAutoStart` value. The MS server page (Manual) doesn't match the 26H2 client.
- Dependent services: **none**. SysMain depends on `rpcss` and `fileinfo` (both running).
- The same cycle done by hand with cmdlets, not with the program: `Set-Service -StartupType Disabled` -> Disabled (`Start` = 4), `Stop-Service` without `-Force` -> Stopped, `Set-Service -StartupType Automatic` and start -> Auto + Running, that is, the same state as at the start.
- Not settled: the state after a restart, a reset of the startup type by Windows Update.

## Detection and undo
- Detection: only the startup type from the services API; `Disabled` -> `Applied`, any other -> `NotApplied`, missing service -> `NotApplicable`. The "running/stopped" state doesn't take part in detection, so `Applied` doesn't prove that the service is stopped (the VM test checks that).
- Undo: snapshot from the journal (existence, startup type, whether it was running). It restores the startup type and starts the service only if it was running before apply; a service that was stopped (Manual) stays stopped. The `original` fallback = `Automatic` (measured on the VM), without delayed start.

## Risks and warnings
- `risk=experimental`.
- Warning in the catalog: "According to Microsoft, this service improves system performance. Microsoft doesn't describe the effects of turning it off."
- The MS services table says "No guidance", and the benefit isn't measured. Running dependent services can block the stop; then the change is rolled back.
- The previous version's description promised an improvement on NVMe and lower CPU usage. None of these claims is confirmed by an MS source, so they don't go into the catalog.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, the same on Home and Pro: before the change `NotApplied`; after apply `Applied`, the service stopped, startup type `Disabled`; after undo `NotApplied`, the service running again and the startup type `Auto`, as before the change.
- **Not checked:** the effect on performance, the state after a restart, the persistence of the setting after Windows Update (an update may restore the service), the path with running dependent services (covered only by a unit test, without the real service).
