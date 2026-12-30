<!-- source: docs/tweaks/disk.reserved-storage.md sha256: 3f45197de13938fa95da28d740e57ff99c787663e09bc41b576ddcbd0fe7600a -->

# disk.reserved-storage – Turn off reserved storage for updates

## Verdict for 26H2
In the program as a setting, risk: caution, with a warning. The mechanism (DISM cmdlets) is documented by MS and works in Windows PowerShell 5.1 on Home and Pro (VM), and the state can be read from an enum without parsing text.

## What it changes
- Apply: `Set-WindowsReservedStorageState -State Disabled` (module `Dism`), then verification with `(Get-WindowsReservedStorageState).ReservedStorageState`; if the state isn't `Disabled`, the script fails.
- Undo: `Set-WindowsReservedStorageState -State <Enabled|Disabled>` from the snapshot saved by `capture` (state before the change); a missing or unknown snapshot -> error without a change.
- Without `-Online`: the cmdlet doesn't have this parameter (the example in the MS documentation uses it, but the VM confirmed it's missing).
- The `ReserveManager` registry is neither written nor read (`ShippedWithReserves` is constant and doesn't reflect the state; hint, not MS).

## Sources
- https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/dism-storage-reserve?view=windows-11 – MS, accessed 2026-10-17 (updated_at 2021-09-06): `DISM /Online /Set-ReservedStorageState /State:Enabled|Disabled`, error "This operation is not supported when reserved storage is in use. Please wait for any servicing operations to complete and then try again later."
- https://learn.microsoft.com/en-us/powershell/module/dism/set-windowsreservedstoragestate?view=windowsserver2025-ps and .../get-windowsreservedstoragestate?view=windowsserver2025-ps – MS, accessed 2026-10-17.
- https://support.microsoft.com/help/4496396/windows-10-how-reserved-storage-works – MS, accessed 2026-10-17 (doesn't mention `ReserveManager` or the size).
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (build 26300.9457), 2026-10-18:
- The `Get-/Set-WindowsReservedStorageState` cmdlets are available in PS 5.1 on Home and Pro (module `Dism` 3.0), `Set-` has the `State` parameter, and doesn't have `-Online`.
- `Get-` returns `Microsoft.Dism.Commands.ReservedStorageStateObject`: `ReservedStorageState` (enum Disabled/Enabled) = **Enabled**, and also `LogLevel` (a separate enum; not to be confused with the state).
- After a Disabled -> Enabled cycle, a new value `MiscPolicyInfo` stays in `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\ReserveManager` (none -> 1); `PassedPolicy` goes back to 1, the other values are unchanged.

## Detection and undo
- Detection: `(Get-WindowsReservedStorageState).ReservedStorageState`; `Disabled` -> `Applied`, `Enabled` -> `NotApplied`; missing cmdlet -> `NotSupported`; unknown value -> error (code 1, result `Unknown`, never a false `Applied`). We don't parse the output of `DISM.exe` (text).
- Error "reserved storage is in use" (pending update): the cmdlet throws an error, the script ends with code 1 and the MS message, detection still tells the truth (`NotApplied`), and the engine rolls the change back. Undo is idempotent: when the state already matches the snapshot, it ends with code 0 without calling `Set-` (which would also fail). Thanks to this the result is `FailedRolledBack` (entry in the change history `Aborted`), not `FailedRollbackIncomplete` with an active entry. The engine result is a conclusion from the code and has no separate test; a unit test checks the undo script without the real command.
- `capture` saves `ReservedStorageState` (not `LogLevel`). Undo restores this state, and when the state already matches, it does nothing.
- **What stays after undo:** the `MiscPolicyInfo` value in `ReserveManager`, which wasn't there before the change. The space freed after turning it off may become visible only after servicing finishes, and after turning it back on, the reserve may appear only after the next update (hint).

## Risks and warnings
- `risk=caution`.
- Warning in the catalog: "When free space is low, updates may fail more often." Note in the catalog: "If Windows has an unfinished update, the change ends with an error and changes nothing."
- The operation isn't possible during servicing, and `MiscPolicyInfo` stays after undo.
- In managed environments (WSUS/ConfigMgr), reserved storage works differently according to the MS description; not tested.
- Restart: not required (the cmdlets' stdout has no restart message; MS doesn't say it explicitly, unconfirmed in MS sources).
- In the registry, `BaseHardReserveSize` = 5 GiB and `BaseSoftReserveSize` = 1.5 GiB are base values, not a measured size of the reserve.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, Home and Pro: before the change `NotApplied` (cmdlet: `Enabled`), after apply `Applied`, after undo `NotApplied`. A registry reading independent of the cmdlet confirmed this: `ReserveManager\PassedPolicy` = 1 before the change, 0 after apply, 1 after undo.
- **Not checked:** the behavior with a real pending update (only a unit test, without the real command), the actual size of the reserve, and managed environments (WSUS/ConfigMgr).
