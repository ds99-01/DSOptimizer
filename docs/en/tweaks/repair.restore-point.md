<!-- source: docs/tweaks/repair.restore-point.md sha256: 30a0d59985f4395e0201486b4ec6cefba46ce2a052f6bf6fe6c191489aeae15b -->

# repair.restore-point – Create a restore point now

## Verdict for 26H2
In the program as an action, risk: safe ("Repairs" category). An on-demand point, created the same way as the points before changes, works on 26H2 Home and Pro when System Protection is turned on. No undo.

## What it changes
The program calls `IRestorePointService.Create("DSOptimizer – manual restore point")` (the name follows the program language; in Polish it is "DSOptimizer – punkt ręczny"). For the duration of the call, it sets `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore\SystemRestorePointCreationFrequency` (the 24-hour limit) to zero, calls `SystemRestore.CreateRestorePoint`, waits (up to 10 s) until the point appears in the list, and restores the previous value of the limit. Results:
- `Created` → `Executed`: "Created restore point "DSOptimizer – manual restore point" (<local time>)."
- `ProtectionDisabled` → `Failed`: "System Protection is turned off for the C: drive – turn it on with the "System Protection" item in this category." The program doesn't silently turn anything on.
- `Failed` → `Failed` with the message and code (`(code N)`), when it is available.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22: a point created by the program before a test change = `Created`; with protection turned off, `CreateRestorePoint` returns "Nie można uruchomić określonej usługi, ponieważ jest ona wyłączona…" (The service cannot be started, either because it is disabled or because it has no enabled devices associated with it.).
- The MS documentation was not checked; the evidence is the VM test described below.

## Defaults on a fresh 26H2
System Protection turned off (`SPP\Clients` without an entry), `SystemRestorePointCreationFrequency` none (reading 2026-10-22, Home and Pro), so on a fresh computer the action ends with `Failed` and points to the "System Protection" item.

## Detection and undo
Not applicable: `kind=action` has no detection or undo. The evidence of the effect is the list of points (the result is `Created` only when the new point is in the list). The created point is deleted manually in the "System Protection" window (Configure → Delete).

## Risks and warnings
- `risk=safe`: a restore point doesn't change anything in the system apart from taking up space within the System Protection limit.
- Requires System Protection to be turned on for C:.
- The point doesn't cover personal files; Windows may delete the oldest points when the allotted space runs out.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. Details from 2026-10-22, Home and Pro:
- System Protection turned off: `Failed`, code 1, the message points to the "System Protection" item, no point was created.
- System Protection turned on: `Executed`, and the point "DSOptimizer – punkt ręczny" (DSOptimizer – manual restore point) is in the `Get-ComputerRestorePoint` list.

## Observed effect
Method: a point created by the program before a test change, and reading `Get-ComputerRestorePoint` and `vssadmin list shadows`. This item creates a point the same way, only with a different description; the item itself is checked in "VM test".
- **Home** (build 26300.9457), 2026-10-22: after protection is turned on, the point is created and is visible in the list and as a shadow copy in `vssadmin list shadows`; with protection turned off, a point can't be created (Windows reports a disabled service).
- **Pro** (build 26300.9457), 2026-10-22: a point before a test change = `Created`; the behavior with protection turned off is the same as on Home.
