<!-- source: docs/tweaks/privacy.diagtrack.md sha256: 208cbdb1104f11d7bdf1c5a34243508ec7d6aa866db714d446bff660f5a80635 -->

# privacy.diagtrack – Turn off the DiagTrack telemetry service

## Verdict for 26H2
In the program as a setting, risk: caution. It is one of the suggested items. A test on a 26H2 VM (Home and Pro) showed that the service is stopped and doesn't start after a restart, and that a Windows Update search after a restart with the service disabled works. No Microsoft documentation for disabling this service; evidence: VM test. The item doesn't promise that Windows stops sending diagnostic data.

## What it changes
- The `DiagTrack` service (`services[]`): `startType=Disabled`, `stop=true`; `scope=machine`. No registry entries and no script (service API in C#).
- Detection is based on the **startup type**, not on whether the service is running. Undo restores the startup type from the snapshot even when the service was in the `StartPending` state at capture time (unit test, without the real command).
- The item doesn't change the `AllowTelemetry` policy (separate item `privacy.diagnostic-data-required`).

## Sources
- Microsoft's page on diagnostic data calls the component "Connected User Experiences and Telemetry", and as management methods lists only policies (`System/AllowTelemetry`, `LimitDumpCollection`, `LimitDiagnosticLogCollection`) and Group Policy; stopping or disabling the `DiagTrack` service isn't described there (**no Microsoft documentation**).
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): change through the service API, VM restart, search through the Windows Update Agent.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (Polish Windows), 2026-10-21: `DiagTrack` startup type **Automatic**, state **Running**; `original` in the catalog = Automatic.

## Detection and undo
- Detection: startup type `Disabled` -> `Applied`; any other startup type -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (the startup type, and starts the service if it was running); `original` = Automatic is only a fallback.

## Risks and warnings
- `risk=caution`, `suggested=true`.
- Warnings in the catalog: "Microsoft doesn't document turning this off, and Windows Update failure data may stop being sent. If you have trouble with updates, undo." and "It doesn't guarantee that Windows stops sending diagnostic data."
- On the VM (Home and Pro) a Windows Update search after a restart with the service disabled worked (details in "Observed effect"). This is one observation, not a guarantee.
- Known limitation of the program: it stops the service only when it is `Running`; a service that is still starting at the moment of apply may run until the restart. The startup type is `Disabled` in both cases.
- A computer restart isn't required (effect right away, persistent after a restart).
- The performance gain wasn't measured.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied` (service `Disabled` and `Stopped`), after undo `NotApplied` (automatic startup type, service `Running`, as before the change). An independent reading confirmed the state after apply.

## Observed effect
- **Home** (Polish Windows), 2026-10-21. Method: service state (startup type, running) after the change and after a VM restart; Windows Update Agent `Search("IsInstalled=0 and Type='Software'")` after the restart. Result: the service is stopped and doesn't start after the restart; search: ResultCode=2 (success), 4 updates, no error. After undo: Automatic and Running.
- **Pro** (Polish Windows), 2026-10-21. Same method and same result.
