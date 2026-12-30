<!-- source: docs/tweaks/perf.vbs-hvci.md sha256: 5a9e3157a8e5b21467533f92ddcb366111e2c2fea1832e6ad6b3734e249e2bf2 -->

# perf.vbs-hvci – Turn off memory integrity (HVCI)

## Verdict for 26H2
In the program as a setting, risk: experimental, in a limited form. Only the narrow variant (memory integrity, `Scenarios\HypervisorEnforcedCodeIntegrity\Enabled` = 0), whose "off" value Microsoft gives. The previous version's variant (additionally `EnableVirtualizationBasedSecurity` = 0) doesn't go in: MS doesn't confirm this value as "off", and it would also turn off the foundation of Credential Guard. Turning off memory integrity lowers kernel protection, so this is a conscious decision by the user, not an "optimization".

## What it changes
- Registry (`registry[]`, written through the C# API): `HKLM\SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity`, value `Enabled`, **DWord**, `0`. `scope=machine`, `requiresReboot=true`. On a fresh 26H2 the key and the value don't exist, so `original` = `<RemoveEntry>`.
- The script (`script`) writes nothing to the registry. It does two things: `detect` reads `Win32_DeviceGuard` (whether memory integrity is running), and `capture` refuses the change (before any write) when `Scenarios\HypervisorEnforcedCodeIntegrity\Locked` means a UEFI lock. The program's engine writes and reverts the value and the key.
- It doesn't touch: `EnableVirtualizationBasedSecurity`, `WasEnabledBy`, `LsaCfgFlags`, `Locked`, `HVCIEnabled` or BCD.

### Decision: `registry[]` + `script`, not `script` alone
The item's state is made up of the registry entry and the script's reading (`StateAggregator`): `Applied` only when both match, `NotApplied` when neither does, `Partial` in all other cases. When the configuration is already `Enabled` = 0 but memory integrity is still running, the result is `Partial`, and the program reports `PendingReboot` after the write. After a restart, when the protection stops running, the state changes to `Applied`.

The registry isn't written by the script, because only for `registry[]` does the engine itself delete, on undo, the empty key created by apply.

The script is needed to refuse on a UEFI lock. Its `capture` runs before any change, and an error stops apply before the registry and the change history are written. The script's `apply` is a no-op: it runs after the registry write, so a refusal there would be a rollback of the change, not a refusal before it.

## Sources
- https://learn.microsoft.com/en-us/windows/security/hardware-security/enable-virtualization-based-protection-of-code-integrity – MS Learn, accessed 2026-10-18 (ms.date 2026-08-14): names memory integrity = HVCI; keys `Scenarios\HypervisorEnforcedCodeIntegrity` (`Enabled`, `Locked`, `WasEnabledBy`); **`reg add ... /v Enabled /t REG_DWORD /d 0 /f`** as the way to turn it off (Troubleshooting section); UEFI lock (turning it off requires access to UEFI and turning off Secure Boot); `Win32_DeviceGuard`: `SecurityServicesRunning`, code 2 = memory integrity; the change requires a restart. Accessed 2026-12-30 (ms.date 2026-10-21), what it protects against: "This feature helps prevent attacks that attempt to modify kernel-mode code for things like drivers." and "HVCI also enforces the Microsoft vulnerable-driver blocklist".
- https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-hvci-enablement – MS Learn, accessed 2026-10-18 (updated_at 2026-06-12): memory integrity on by default on clean installations of Windows 11 on compatible hardware; Windows 11 22H2 and later shows a warning in Windows Security when it is off.
- https://learn.microsoft.com/en-us/windows/security/identity-protection/credential-guard/configure – MS Learn, accessed 2026-10-18 (updated_at 2026-10-08): a separate Credential Guard switch (`LsaCfgFlags`); the reason why we don't set `EnableVirtualizationBasedSecurity` to zero.
- https://techcommunity.microsoft.com/blog/windows-itpro-blog/expanding-memory-integrity-protection-across-windows-devices/4551984 – MS post (Windows IT Pro Blog), accessed 2026-10-18: only the title and address are confirmed (announcement of extending the protection to more devices); the page content wasn't downloaded. The date "from October 2026" comes from press reports, not from Microsoft; the catalog doesn't give the criteria.
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Reading from the Home and Pro VMs (build 26300.9457), 2026-10-18 (Home = Pro), Gen2:
- `Win32_DeviceGuard`: `VirtualizationBasedSecurityStatus` = 0 (according to MS: VBS not enabled), `SecurityServicesConfigured` = [0], `SecurityServicesRunning` = [0]. Memory integrity **isn't running** on a fresh VM.
- The key `...\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity` **doesn't exist** (no `Enabled`, `Locked`, `WasEnabledBy`). The key `Control\CI\State` doesn't exist (no `HVCIEnabled`). In `Control\DeviceGuard` there are no VBS values; `LsaCfgFlags` none.
- Conclusion: `original` for `Enabled` = no value and no key (`<RemoveEntry>`). `CI\State\HVCIEnabled` isn't suitable as a detection signal (on a fresh system the key is missing), so it isn't used.

## Detection and undo
The state consists of two signals (see "Decision" above), both numeric, without parsing language-dependent text:
1. Configuration (`registry[]`): `Enabled` = DWORD 0 → `Match`; missing value, 1 or another type → `Mismatch`.
2. Real state (`script.detect`), in this order:
   - First, reading `Enabled` (read-only). Missing value, a type other than DWord or a value ≠ 0 → the script returns `NotApplied` and **doesn't query CIM**: without the configuration `Enabled` = 0 the tool hasn't applied anything, so the service state doesn't matter.
   - Only with `Enabled` = DWord 0: `Get-CimInstance Win32_DeviceGuard` (namespace `root\Microsoft\Windows\DeviceGuard`); the `SecurityServicesRunning` field is an array, so the check is whether it contains the value 2 (not equality). Contains 2 → `NotApplied`, otherwise `Applied`. A CIM error, and also no answer (`$null` instead of an instance, an instance without `SecurityServicesRunning` or an empty array), ends the script with a code ≠ 0 (state unknown), never `Applied`.

Tweak result: `Applied` only when the configuration = 0 **and** memory integrity isn't running. Configuration 0, but the service is still running (before the restart) → `Partial`; after a write with `requiresReboot=true` this gives the result `PendingReboot`, after the restart `Applied`. No configuration (fresh VM, state after undo, memory integrity turned on by Windows) → `NotApplied`, regardless of `SecurityServicesRunning`. After undo the state is `NotApplied` also before the restart.

Apply on a system where memory integrity isn't running (VM): writing `Enabled` = 0 gives `Applied` right away with the `requiresReboot` flag. Refusal on a lock: `capture` reads `Scenarios\HypervisorEnforcedCodeIntegrity\Locked` (read-only): missing value or DWORD 0 → `Unlocked`; DWORD 1 → error with a message about the UEFI lock and turning off Secure Boot; any other type or value → error (we don't guess). A `capture` error stops apply before any change (to the registry and the journal), result `Failed`, not a success. MS doesn't describe whether the registry `Locked` = 1 always corresponds to a lock in the firmware, which is why the refusal is cautious.

Undo: the engine restores `Enabled` from the snapshot in the journal (the previous value or its absence); when the value wasn't there, it deletes it, and by that rule also the empty key created by apply. The `original` fallback = `<RemoveEntry>`. Restoring `Enabled` = 1 (if it was there) takes effect after a restart. The `undo` script changes nothing as long as there is an entry in the journal.

**Undo works only after an apply done by this tool.** Without an entry in the change history (the "defaults from the catalog" path) it's unknown whether memory integrity was on, and `original` = `<RemoveEntry>` from the VM is true only for hardware without HVCI (where HVCI is on by default, the "default" is `Enabled` = 1). That's why the `undo` script fails with an empty `$Snapshot` (message: no entry in the change history, nothing was changed, set it by hand in Windows Security). Undo runs in reverse order (first the script, then the registry) and stops at the first error, so `Enabled` stays untouched and the result is `UndoIncomplete` (CLI code 4), not a success.

Lock and policies: when VBS is locked (`Control\DeviceGuard\Locked`) or memory integrity is enforced by Group Policy or MDM, writing `Enabled` = 0 may not work, and the item stays in `Partial` / `PendingReboot`. There is no false `Applied` (detection also reads `Win32_DeviceGuard`). Not verified (no such hardware or configuration in the tests).

## Risks and warnings
- `risk=experimental`.
- Warnings in the catalog: "Weaker protection of the system kernel against malicious drivers. Windows Security will show a warning." and "You can undo only a change made in DSOptimizer. Otherwise, turn the protection on by hand in Windows Security."
- Turning it off lowers kernel protection. MS turns memory integrity on by default on clean installations on compatible hardware and has announced extending this to more devices (Windows IT Pro Blog post; the date "from October 2026" comes from press reports, not from Microsoft).
- Windows Security will show a warning.
- With a UEFI lock the item refuses, and turning it off requires turning off Secure Boot.
- No claims about WSL2/Hyper-V/Docker (no downloaded MS source says this) and no performance numbers (the "10-25% CPU" description from the previous version has no MS source).
- The impact on performance wasn't measured, and Microsoft doesn't give the gain.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): writing the configuration, the restart and undo **Passed** on each version.
- Details from 2026-10-18, the same on Home and Pro: after apply `Applied`, after a real restart still `Applied`, and the `HypervisorEnforcedCodeIntegrity` key created by apply doesn't exist after undo. Before the change and after undo the program showed `Partial` at that time, because an earlier version of detection was in use.
- After the detection fix, 2026-10-21: before the change `NotApplied`, after apply and after the restart `Applied`, after undo `NotApplied`.

**Real state not tested on a VM:** on a fresh Gen2 VM memory integrity isn't running (`VirtualizationBasedSecurityStatus` = 0). So the test checks the configuration (write, restart, undo, disappearance of the key) and that `Win32_DeviceGuard` still doesn't report 2 in `SecurityServicesRunning`, not the actual turning off of running protection. The scenario "configuration off, memory integrity still running" (`PendingReboot`, then `Applied` after the restart), the refusal on `Locked` = 1 and detection from different `SecurityServicesRunning` arrays are covered by unit tests, without the real command.

**Not checked:** whether VBS starts after being turned on on a Gen2 VM, the behavior with a real UEFI lock, the effect on hardware with memory integrity running.
