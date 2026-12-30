<!-- source: docs/tweaks/repair.system-protection.md sha256: 017fb65c65f486b0382bbf81b579ce137e27447947ec7c7b722335109bfc9185 -->

# repair.system-protection – System Protection

## Verdict for 26H2
In the program as a setting, risk: safe ("Repairs" category). On a fresh 26H2 Home and Pro, System Protection is turned off, so no restore point is created; `Enable-ComputerRestore -Drive 'C:\'` turns it on the same way as the "System Protection" window, and the effect can be read from the registry. Undo turns protection off only if the program turned it on, and doesn't delete existing points.

## What it changes
- Apply: `Enable-ComputerRestore -Drive 'C:\'`. Undo: `Disable-ComputerRestore -Drive 'C:\'`. Windows sets the space limit itself (3% of the volume, the same value as when turned on from the window); the program doesn't run `vssadmin`.
- Reading the state: the identifier of volume C: (CIM `Win32_Volume`, `DriveLetter='C:'`, `DeviceID` = `\\?\Volume{GUID}\`) and the REG_MULTI_SZ value `{09F7EDC5-294E-4180-AF6A-FB0E6A0E9513}` in `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SPP\Clients`, 64-bit view.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22.
- The rule that links the entry to volume C: – protection is on when any element of the value contains the GUID of volume C: from `Win32_Volume`.
- The MS documentation was not checked; the evidence is the VM test described below.

## Defaults on a fresh 26H2
Home and Pro (reading 2026-10-22): `SPP\Clients` without an entry, `vssadmin list shadowstorage` = "No items found", `SystemRestore\DiskPercent` = 15 (an old value that doesn't match the limit), `SystemRestorePointCreationFrequency` none.

## Detection and undo
- Detect: an entry for volume C: in `SPP\Clients` = `Applied`, no entry (or no key/value) = `NotApplied`, regardless of whether shadow copies (points) still exist. If volume C: can't be determined or the registry can't be read = script error = unknown state (not `NotApplied`).
- Apply counts as success only after verification (the C: entry exists); otherwise the error "System Protection wasn't turned on…". Already turned on = `AlreadyApplied`.
- Capture saves the state before the change (`Applied` or `NotApplied`). Undo: snapshot `NotApplied` = `Disable-ComputerRestore`, then verification (the entry is gone); `Applied` = protection stays on, nothing changes; no snapshot (no history entry, also an entry from before 4.0.2) = refusal without changes, because it's unknown who turned protection on.

## Risks and warnings
- `risk=safe`.
- Warnings in the catalog: "Undo turns protection off: no new points are created, and you can't restore the system from existing ones (they stay on the disk)." and "Turning it on doesn't create a point – the first one is created before a change or with "Create a restore point now"."
- The full text of the first warning: "Turning off System Protection blocks the creation of new restore points and restoring the system from existing ones. Existing points stay on the disk (they take up space) and come back when protection is turned on again; they can be deleted in the 'System Protection' window (Configure → Delete)."
- Windows sets the space limit (3% of the C: drive on the measured machine); the program doesn't change it.
- Turning it on alone doesn't create a point. Turning protection off "with deletion of points" (`vssadmin delete shadows`) is a separate, irreversible operation that isn't here and wasn't measured.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-22, Home and Pro: before the change `NotApplied`, after turning on `Applied`, after undo `NotApplied`. The entry for volume C: in `SPP\Clients` appeared after turning on and was gone after undo, and the final value was the same as before the change.

## Observed effect
Method: reading `SPP\Clients`, `vssadmin list shadowstorage` and `Get-ComputerRestorePoint` before and after the change; a point created after turning it on.
- **Home** (build 26300.9457), 2026-10-22: turning it on from the "System Protection" window (`SystemPropertiesProtection.exe` → "Konfiguruj" (Configure) → "Włącz ochronę systemu" (Turn on system protection)) and `Enable-ComputerRestore -Drive 'C:\'` (24–26 ms) give the same state: an entry in `SPP\Clients`; the shadow storage is created with the first point, with a limit of 2,052,367,196 B = 3.0% of the 68,412,239,872 B volume. `Disable-ComputerRestore -Drive 'C:\'` removes the entry, but the point stays (`Get-ComputerRestorePoint` and `vssadmin list shadows` see it after 3 s, 60 s and after a VM restart); after `Enable-ComputerRestore` again, the point is back in the list. With protection turned off, a point can't be created (WMI: the service is disabled).
- **Pro** (build 26300.9457), 2026-10-22: exactly the same as on Home (in two runs).
