<!-- source: docs/tweaks/repair.winget.md sha256: 3833855802349581f033600cd4a1005ad421d34d491bb6d39746e93ed4da346b -->

# repair.winget – Repair winget (App Installer)

## Verdict for 26H2
In the program as an action, risk: safe ("Repairs" category). On a fresh installation `winget` is sometimes unavailable because the `winget.exe` alias is missing from the account profile. Registering the existing "App Installer" package for the account restores the alias without downloading anything and works on 26H2 Home and Pro. No undo.

## What it changes
Script (`script.apply`), only for the account that started DSOptimizer:
1. Refusal when the SID of the process ≠ the SID of the signed-in user: "The winget repair works only for the account DSOptimizer runs on: run DSOptimizer on account <name>." Nothing was changed. When the program can't determine the signed-in user, the action refuses and advises starting DSOptimizer again in that user's session, and if there is no taskbar, first `explorer.exe` from Task Manager.
2. Reading: the `Microsoft.DesktopAppInstaller` package in the `Installed` state for the account (`Get-AppxPackage -AllUsers`, the `PackageUserInformation` entry) and `winget --version` from the account's `%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe` alias.
3. Both conditions met (code 0 and a version number `v<digits>` in the output) → "winget works (version <v>), nothing was changed." without registration.
4. Otherwise `Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe` (registration of the package already present in the system; no download, no `-Path`, no modules from the internet) and a new reading by the same criterion.
5. Success (`Executed`) only after verification: "Registered "App Installer" again for account <SID>: winget works (version <v>, verified)."
6. When it still doesn't work after registration, or the package is missing: an error (`Failed`) "Registration didn't help: <state>. Update "App Installer" in Microsoft Store: ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1."

The program doesn't check a minimum version: not measured (the 26H2 image has one version, and we don't download an older package).

## Sources
- Measurements on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22.
- The Store ID of "App Installer", `9NBLGGH4NNS1`: the page `https://apps.microsoft.com/detail/9NBLGGH4NNS1` ("App Installer") and the Microsoft page "Use WinGet" give the same ID (checked 2026-10-22).
- Other MS documentation was not checked; the evidence is the VM test described below.

## Defaults on a fresh 26H2
Package `Microsoft.DesktopAppInstaller_1.26.509.0_x64__8wekyb3d8bbwe` (in the image `…_2025.926.104.0_neutral_~_…`) in the `Installed` state for the account, the `winget.exe` alias exists (ReparsePoint, length 0), `winget --version` = `v1.11.510`, code 0. On a fresh VM the action therefore ends with "winget działa …, nic nie zmieniono." (winget works …, nothing was changed.).

## Detection and undo
Not applicable: `kind=action` has no detection or undo. The evidence of the effect is the verification (`winget --version` code 0 with a version, and the package `Installed` for the account).

## Risks and warnings
- `risk=safe`: registering the existing package restores the alias; when winget already works, nothing changes.
- The action doesn't download or install anything; without the package in the system it ends with an error that points to the Store.
- It only confirms that `winget --version` runs; whether the sources work (`winget search`, `install`) needs the network and isn't verified (`winget source list` alone ends with code 0 also offline).
- Only the account DSOptimizer runs on; from another administrator account it refuses.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version. Details from 2026-10-22, Home and Pro:
- Program on a different administrator account: refusal (`Failed`, "… run DSOptimizer on account <name>."), the package state unchanged.
- Program on the signed-in user's account, after the `winget.exe` alias was deleted: `Executed`, "Registered "App Installer" again … winget works (version v1.11.510, verified)." An independent `winget --version` on that account gave code 0.
- **Not checked:** the repair when the package isn't registered for the account. That state can't be prepared (`Remove-AppxPackage` = 0x80073CFA, "part of Windows"), so the test breaks only the alias itself.

## Observed effect
Method: on the signed-in user's account, with administrator rights, deleting the `winget.exe` alias, then `Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe` and `winget --version`.
- **Home** (build 26300.9457), 2026-10-22: after the alias is deleted, `winget` = "Nie można odnaleźć określonego pliku" (The system cannot find the file specified), the package is still `Installed`; registration by family name (0.4–0.5 s) restores the alias, `winget --version` = `v1.11.510`, code 0.
- **Pro** (build 26300.9457), 2026-10-22: identical (registration 0.53 s). With a network: `winget source list` code 0, `winget search PowerToys` downloaded the source and returned a result, code 0 (the action doesn't check this).
