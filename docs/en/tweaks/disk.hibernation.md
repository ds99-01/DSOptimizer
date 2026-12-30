<!-- source: docs/tweaks/disk.hibernation.md sha256: 11d8f314f34f62478a6f92ee693a64fedef8d4f42af3e79b792eabfcd5d4dbdb -->

# disk.hibernation – Turn off hibernation

## Verdict for 26H2
In the program as a setting, risk: experimental. The mechanism (`powercfg /hibernate off|on`) is documented by MS, but apply and undo haven't been checked on any machine that supports hibernation (Hyper-V VMs don't support it), so the item stays experimental until it is verified on real hardware.

## What it changes
- Apply: `powercfg.exe /hibernate off`, only when detection says `NotApplied`. On a machine without hibernation support (`NotSupported`) the engine refuses apply, and the script also fails on its own without calling `powercfg` (nothing is written).
- Undo: `powercfg.exe /hibernate on`, only when the snapshot from `capture` says `Enabled`. `/h on` is skipped (code 0) only with the same evidence as `capture` `Enabled` (hibernation file present and `HibernateEnabled` not equal to 0); the "half-applied" state (`HibernateEnabled` = 0, the file is still there) is not "already on", so rollback calls `/h on`. After `/h on` the script checks the same evidence (it assumes that `HiberFilePresent` refreshes right after `/h on`; MS doesn't describe this, and it can't be checked on a VM). Snapshot `Disabled` or `Unsupported`: nothing to restore (code 0). No snapshot or an unknown value: error (it's unclear whether to turn hibernation on).
- Apart from `powercfg`, the scripts write nothing. Side effect of `powercfg /h off` itself, observed on the VM: it creates `HKLM\SYSTEM\CurrentControlSet\Control\Power\HibernateEnabled` = DWORD 0.
- It doesn't change the file type (`/hibernate /type`) or size (`/size`).

## Sources
- https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/powercfg-command-line-options – MS, accessed 2026-10-17: `/hibernate on|off`, `/type reduced|full`, `/size`.
- https://learn.microsoft.com/en-us/troubleshoot/windows-client/setup-upgrade-and-drivers/disable-and-re-enable-hibernation – MS, accessed 2026-10-17: `powercfg.exe /hibernate off|on`; after hibernation is turned off, hybrid sleep doesn't work (warning about data loss on power failure).
- https://learn.microsoft.com/en-us/windows/win32/power/system-power-states – MS, accessed 2026-10-17: hibernation file sizes, fast startup as hibernation after signing out.
- https://learn.microsoft.com/en-us/windows/win32/api/winnt/ns-winnt-system_power_capabilities – MS, accessed 2026-10-18 (page with updated_at 2024-02-22): `SystemS4` = "the operating system supports sleep state S4 (hibernation)", `HiberFilePresent` = "the system hibernation file is present".
- https://learn.microsoft.com/en-us/windows/win32/api/powerbase/nf-powerbase-callntpowerinformation – MS, accessed 2026-10-18: `CallNtPowerInformation` (PowrProf.dll), level `SystemPowerCapabilities` (4) returns `SYSTEM_POWER_CAPABILITIES`; "represents the currently supported power capabilities. It may change as drivers are installed".
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (build 26300.9457), 2026-10-18 (Home = Pro):
- `powercfg /a`: "The system firmware does not support hibernation" (also S1, S2, S3, S0 Low Power Idle); `C:\hiberfil.sys` doesn't exist at any step.
- `Control\Power\HibernateEnabled`: **none**; `HibernateEnabledDefault` = DWORD 1; `HiberFileSizePercent` = DWORD 0; `Control\Session Manager\Power\HiberbootEnabled` = DWORD 1; `Session Manager\Power\HibernateEnabled` – none.
- `powercfg /h off` ends with code 0 and, **despite the missing support**, creates `HibernateEnabled` = 0; `powercfg /h on` ends with code 1.

## Detection and undo
No parsing of `powercfg` text (it is localized, and `powercfg /a` returns code 0 even when hibernation is missing). The `detect` script reads:
- `CallNtPowerInformation(SystemPowerCapabilities)` through `Add-Type` (byte 6 = `SystemS4`, byte 8 = `HiberFilePresent`, layout from the MS documentation: `BOOLEAN` fields one after another),
- `HKLM\SYSTEM\CurrentControlSet\Control\Power\HibernateEnabled` (64-bit view).

Rules (in this order):
1. `HibernateEnabled` = 0 and no hibernation file -> `Applied`.
2. `SystemS4` = TRUE, or the hibernation file exists, or `HibernateEnabled` = 0 (but the file is still there) -> `NotApplied`.
3. In all other cases (`SystemS4` = FALSE, no file, `HibernateEnabled` not equal to 0, including a missing value) -> `NotSupported`. A clean VM (Home and Pro, 2026-10-18) returned `NotSupported`, which confirms rule 3 only indirectly: `SystemS4` wasn't read on the VM directly.

`capture` saves the state from before the change only with evidence: `Enabled` requires a hibernation file (`HiberFilePresent` = TRUE, a field documented by MS) and `HibernateEnabled` not equal to 0; `Disabled` = an explicit `HibernateEnabled` = 0 and no file (`Applied`); `Unsupported` = `NotSupported`. `SystemS4` = TRUE alone, without a hibernation file and without an explicit `HibernateEnabled` = 0 (a computer with S4 support on which hibernation is off by default), is ambiguous: `capture` fails, so the engine stops apply before any change, and undo will never turn on hibernation that wasn't there. Detection (`NotApplied`) shares the same inputs, but it is apply that is gated by `capture`. `original` doesn't apply (script tweak).

**Uncertainty (MS doesn't describe this):** the MS documentation doesn't say how `SystemS4` behaves after `powercfg /h off`, so rule 1 doesn't rely on `SystemS4`: the "off" state is an explicit `HibernateEnabled` = 0 and no file. On one machine outside the tests, with hibernation off (Windows 11 Pro 26200, 2026-10-18), `SystemS4` stays TRUE, but that is one observation, not a guarantee. The value `HibernateEnabled` = 0 without hardware support (as on the VM after `/h off`) is reported as `Applied` (hibernation really is off); that's why apply first requires the `NotApplied` state. Unit tests check all these cases, but without the real `powercfg`.

## Risks and warnings
- `risk=experimental` (design decision): not checked on hardware with hibernation support.
- Warnings in the catalog: "Without hibernation, losing power during sleep, such as when a laptop battery runs out, can cause loss of unsaved data." and "Fast startup and hybrid sleep stop working."
- Basis (MS documentation, **not a VM test result**): fast startup uses the hibernation file (the sentence "powercfg /h off turns off Fast Startup" doesn't appear literally in MS sources); without hibernation, hybrid sleep doesn't work (MS warning about data loss on power failure).
- `HiberbootEnabled` = 1 on the VM despite "Fast Startup: Hibernation is not available": this value doesn't prove that fast startup works.
- Undo turns hibernation on with the default `powercfg /h on` settings; the program neither saves nor sets the previous `/type` and `/size`.
- Restart: MS doesn't state a requirement; `requiresReboot` = false, unconfirmed.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows).
- Detecting the state on a machine without hibernation support: **Passed** on each version, result `NotSupported`. Whether the registry stayed unchanged was not checked separately in this test.
- Turning hibernation off and back on: **Skipped** on each version, because the Hyper-V VM doesn't support hibernation (S4).
- **Not checked (hardware with hibernation support is needed):** turning it off with `powercfg /h off` and the removal of `hiberfil.sys`, undo with `/h on`, the behavior of `SystemS4` after turning it off, the effect on fast startup and boot time, the default file type (full/reduced), and whether `on` after `off` restores the previous file type and size. The item stays `risk=experimental`.
