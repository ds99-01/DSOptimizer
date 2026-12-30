<!-- source: docs/tweaks/repair.store.md sha256: ebc1fde08e435f9b60a719efc53ce3109dcb59dcf7c404fca74f148c11af67d3 -->

# repair.store – Repair Microsoft Store on this account

The old ID `tools.store-repair` and the previous version's alias `tool_msstore` still work.

## Verdict for 26H2
In the program as an action, risk: caution ("Repairs" category). The action registers again, from its manifest, the `Microsoft.WindowsStore` package that is already on the disk, for the account running DSOptimizer (a mechanism from the MS documentation), and counts it as a success only after verification. It doesn't install Microsoft Store and doesn't promise it on LTSC. The previous version used `wsreset.exe -i`, which was unreliable (measured: exit code 0 on an error).

## What it changes
Changes the registration of the `Microsoft.WindowsStore` app package for one account (the one that started DSOptimizer). The package files in `C:\Program Files\WindowsApps\…` stay unchanged; nothing is downloaded. Flow:
1. When the program runs on a different account than the signed-in user: `Failed` "The Microsoft Store repair works only for the account DSOptimizer runs on: run DSOptimizer on account <name>. Nothing was changed." Measured reason: registration from the `Administrator` account adds the package to the Administrator, while the signed-in user's entry stays unchanged. When the program can't determine the signed-in user, the action refuses and advises starting DSOptimizer again in that user's session, and if there is no taskbar, first `explorer.exe` from Task Manager.
2. `Get-AppxPackage -AllUsers -Name 'Microsoft.WindowsStore'` (the exact name, because the `*Store*` pattern also catches `Microsoft.StorePurchaseApp`; without `-AllUsers` the `PackageUserInformation` field is empty – measured).
3. `Add-AppxPackage -Path "<InstallLocation>\AppxManifest.xml" -Register -DisableDevelopmentMode` (example 3 from the MS documentation). A command error: `Failed` with its message.
4. Verification: the package for the account in the `Installed` state and `Status` = `Ok` → `Executed` with the version and the full package name; otherwise `Failed`.

### Package on the disk, but not registered for the account
What it does depending on the package state:
- The account has an `Installed` entry: registering again, even when other versions of the package are also on the disk.
- The package is on the disk, but the account has no `Installed` entry (e.g. `Staged` for `S-1-5-18` or an entry of another account only): registration and verification.
- The package isn't on the disk (e.g. LTSC): `Failed` "The Microsoft Store package isn't installed for this account; this action doesn't install it.", without registration or downloading.
- Several packages (it's unclear which one to register), no install location or an unreadable `AppxManifest.xml`: `Failed` without registration.

The script never calls `wsreset.exe` or `Remove-AppxPackage`.

## Sources
- MS: `Add-AppxPackage` (ms.date 2023-05-15), accessed 2026-10-19: https://learn.microsoft.com/en-us/powershell/module/appx/add-appxpackage – example 3 "Add a disabled app package in development mode" (`Get-AppxPackage … InstallLocation`, `Add-AppxPackage -Path $ManifestPath -Register -DisableDevelopmentMode`); `-DisableDevelopmentMode` registers "an existing app package installation that has been disabled, didn't register, or has become corrupted".
- MS: `Get-AppxPackage` (ms.date 2023-05-15), accessed 2026-10-19: https://learn.microsoft.com/en-us/powershell/module/appx/get-appxpackage – the `-AllUsers` parameter.
- MS: "What's new in Windows 11 Enterprise LTSC 2024" (ms.date 2026-07-15), accessed 2026-10-19: https://learn.microsoft.com/en-us/windows/whats-new/ltsc/whats-new-windows-11-2024 – "Support for LTSC by apps and tools, such as in-box apps and Microsoft Store, that are designed for the general availability channel release of Windows might be limited." (the only verbatim MS quote about the Store on LTSC; it says "support might be limited", not "there's no Store").
- VM measurement, 26H2 Home and Pro (build 26300.9457), 2026-10-22: the `Staged` state, registration from the manifest, verification.
- Reading on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-19:
  - Registration from the `Administrator` account, outside the user session: before it 0 packages for this account; it finishes without errors in about 2 s and adds the Store to the Administrator account, while the signed-in user's entry stays unchanged.
  - Registration in the signed-in user's session: `Ok` in about 2 s, `Status` after = `Ok`; no change is visible, because the package was already registered.
  - `wsreset.exe -i`: exit code 0 on error 0x80070520 (the Administrator account outside the user session) and 0x80072ee7 (the user session), so code 0 doesn't prove success; the action doesn't use it.

## Defaults on a fresh 26H2
Package `Microsoft.WindowsStore` 22506.1400.2.0, `Status` = `Ok`, `Installed` for the user account, `InstallLocation` = `C:\Program Files\WindowsApps\Microsoft.WindowsStore_22506.1400.2.0_x64__8wekyb3d8bbwe` on 26H2 Home and Pro VMs (`Get-AppxPackage -AllUsers` reading from 2026-10-19). The `Administrator` account didn't have the Store until it was registered from its session.

## Detection and undo
Not applicable: `kind=action` has no detection or undo. Registering a package has no reverse operation, hence `risk=caution`, and the warning in the catalog describes what a failed attempt can do. The evidence of the effect is the verification in the script (the package for the account in the `Installed` state, `Status` = `Ok`); exit code 0 isn't possible without it.

## Risks and warnings
- `risk=caution`: changes the registration of a system package; a failed attempt may leave Microsoft Store unregistered for the account; no undo.
- The action doesn't install Microsoft Store. For LTSC, Microsoft writes that support for in-box apps and Microsoft Store "might be limited" (quote above); when the package is missing, the action ends with an error, without unofficial scripts that install the Store.
- Checking whether the Store starts and signs in after registration needs the network; the action confirms only the package state (`Status` = `Ok`), not that the Store works.
- Works only for the account that started DSOptimizer. With "run as a different administrator" (administrator account ≠ signed-in user) the action refuses and changes nothing, because the registration would go to the wrong account.
- Store in use (Home and Pro VMs, 2026-10-22): right after sign-in, `Add-AppxPackage -Register` returns `0x80073D02` ("aplikacje trzeba zamknąć: Microsoft.WindowsStore" (the apps must be closed: Microsoft.WindowsStore)), although no process from the Store package is visible; the same registration about 76–80 s after `explorer.exe` starts goes through. The action then ends with an error with the message "Microsoft Store is in use right now … close the Store, wait a minute and run the repair again" (the details of the original error are in the same message). The program doesn't close the Store itself (no `-ForceApplicationShutdown`).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro, no network: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. Details from 2026-10-22, Home and Pro:
- `repair-store-other-account` (program on a different administrator account): refusal, the package list unchanged.
- `repair-store-register-dso` (package `Installed` for the signed-in user): `Executed`, "registered again".
- `repair-store-staged-dso` (package on the disk without an entry for the account): `Executed`, and an independent reading after the repair showed `Installed` and `Status` = `Ok`.
- In the first run `repair-store-register-dso` failed on both VMs because of `0x80073D02` (the Store "in use" right after sign-in, see "Risks and warnings"). Since then the test waits 120 s from the start of `explorer.exe`.
- Click in the program, 2026-12-30 (Pro, English Windows, build 26300.10251; mouse driven by a script, signed-in user's session), no network: after confirmation the action succeeded, and the package, version 22611.1401.10.0, has the state `Ok`. The Store itself wasn't started.
- **Not checked:** the Store working after the repair (VM without a network), a computer without the Store package, e.g. LTSC (only unit tests, without the real command), and clicking this item in the program on Home and on Polish Windows (the automated tests ran it from the command line).

## Observed effect
Method (2026-10-22, 3 runs on Home and Pro, build 26300.9457): on the signed-in user's account, with administrator rights, `Remove-AppxPackage -Package <Store PackageFullName>`, a `Get-AppxPackage -AllUsers` reading, `Add-AppxPackage -Register <InstallLocation>\AppxManifest.xml -DisableDevelopmentMode`, a new reading.
- Before registration: `Get-AppxPackage -AllUsers` shows for the Store only `S-1-5-18` = `Staged`, without an entry for the user account.
- After registration: `Installed` for the user account, `Status` = `Ok`; the "Microsoft Store" window opens (offline page).
- Without registration (and without a network): starting the Store in the `Staged` state doesn't open a window (Home: no window within 71 s; Pro: File Explorer opens "Dokumenty" (Documents) in the first run, nothing in the repeat).
