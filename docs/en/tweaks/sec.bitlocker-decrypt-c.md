<!-- source: docs/tweaks/sec.bitlocker-decrypt-c.md sha256: 39d087fc6de3e5c881862ddba5000489cc4d1f42bd8871e2fa55b1ec4659e975 -->

# sec.bitlocker-decrypt-c – Turn off BitLocker encryption on the C: drive

## Verdict for 26H2
In the program as an action, risk: caution. The block on automatic encryption is a separate item, `sec.bitlocker-prevent-auto`. How it works:
- The action has no detection, journal or undo. The only evidence of the effect is the **verification** of `ConversionStatus` after `Decrypt`; a mismatched reading gives an exit code ≠ 0 (`Failed`), not a green `Executed`.
- `Decrypt` returns right away, and Windows decrypts in the background (even after a restart), so the action **doesn't wait** for the end. Success means "decryption started or in progress", not "drive decrypted".
- Auto-unlock keys of other drives (`FVE_E_AUTOUNLOCK_ENABLED`) are `Failed`; the action doesn't remove them itself (that would change other drives, a user decision).

## What it changes
- The script (PowerShell 5.1) calls WMI only through two helper functions: `Get-DsoVolumeConversionStatus` (reading the state) and `Invoke-DsoVolumeDecrypt` (decryption). They use `Get-CimInstance -Namespace root\CIMV2\Security\MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume -Filter "DriveLetter='C:'"` and `Invoke-CimMethod` with the method `GetConversionStatus` or `Decrypt`. Unit tests replace both functions, so they don't run the real command.
- Decisions only by WMI numeric codes and the `ConversionStatus` enum (0 FullyDecrypted, 1 FullyEncrypted, 2 EncryptionInProgress, 3 DecryptionInProgress, 4 EncryptionPaused, 5 DecryptionPaused), without language-dependent text. The percentage (`EncryptionPercentage`) goes only into the message: MS "Always use ConversionStatus".
- Result paths:
  - `ConversionStatus` = 0 before: `Executed`, message "C: isn't encrypted – nothing was changed", `Decrypt` **isn't called**.
  - 1, 2, 4: `Decrypt`, verification; status 3 afterwards: `Executed` "Decryption of C: started: N% encrypted. Windows continues in the background, even after a restart."; status 0 afterwards (very small volume): `Executed` "Decryption of C: finished (ConversionStatus = 0)."
  - 3, 5: `Decrypt` (MS: resume), verification; 3 afterwards: `Executed` "Decryption of C: in progress: N% encrypted. …".
  - `Decrypt` returns `0x80310029` (`FVE_E_AUTOUNLOCK_ENABLED`): `Failed` with the message "First remove the auto-unlock keys of other drives (Clear-BitLockerAutoUnlock) – the action doesn't do this"; `ClearAllAutoUnlockKeys` isn't called.
  - Another code ≠ 0 from `Decrypt` (for example `0x80310000` `FVE_E_LOCKED_VOLUME`) or a status after `Decrypt` outside {0, 3}: `Failed` with the hex code or the status value.
  - No C: volume in WMI (empty result): `Failed` "Couldn't find the C: volume …", never `Executed`. An error in any WMI call (before, `Decrypt`, after) is `Failed`, it isn't swallowed. Unknown `ConversionStatus` (> 5) or `ReturnValue` ≠ 0 when reading before `Decrypt`: `Failed`, `Decrypt` isn't called.
- Doesn't touch: the registry, services, other drives or auto-unlock keys, protectors, `manage-bde`, cmdlets of the BitLocker module.

## Sources
- MS Learn, `Win32_EncryptableVolume.Decrypt` (namespace `Root\CIMV2\Security\MicrosoftVolumeEncryption`, ms.date 2018-05-31): https://learn.microsoft.com/en-us/windows/win32/secprov/decrypt-win32-encryptablevolume
  - "begins decryption of a fully encrypted volume, or resumes decryption of a partially encrypted volume"; "When encryption is paused or in-progress, this method reverts the encryption and begins decryption. After decryption completes, all key protectors on this volume are removed".
  - "This method returns immediately. If the volume is already fully decrypted and no other errors exist, this method returns 0."
  - Codes: `FVE_E_LOCKED_VOLUME` 0x80310000, `FVE_E_AUTOUNLOCK_ENABLED` 0x80310029 ("keys used to automatically unlock data volumes are available. Use ClearAllAutoUnlockKeys to remove these keys").
  - "Calling the Decrypt method leaves data unprotected."
- MS Learn, `Win32_EncryptableVolume.GetConversionStatus` (ms.date 2018-05-31): https://learn.microsoft.com/en-us/windows/win32/secprov/getconversionstatus-win32-encryptablevolume
  - `ConversionStatus` 0–5 as above; `EncryptionPercentage` 0–100: "an encryption percentage of 0 or 100 does not necessarily indicate that the disk is fully decrypted or fully encrypted. Always use ConversionStatus".
- MS Learn, `Disable-BitLocker` (BitLocker module, a hint, we don't use it): "removes all key protectors and begins decrypting": https://learn.microsoft.com/en-us/powershell/module/bitlocker/disable-bitlocker

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (build 26300.9457, 2026-10-18):
- The `Win32_EncryptableVolume` class (`root\CIMV2\Security\MicrosoftVolumeEncryption`, filter `DriveLetter='C:'`) **exists and returns 1 volume on Home and Pro**. `GetConversionStatus` returns the fields `ReturnValue`, `ConversionStatus`, `EncryptionPercentage`, `EncryptionFlags`, `WipingPercentage`, `WipingStatus` (type `UInt32`; same shape on both editions).
- **Reading of 2026-10-18:** Home `ConversionStatus` = 2 (EncryptionInProgress), `EncryptionPercentage` = 78, `ProtectionStatus` = 0 (Off), 0 protectors; Pro `ConversionStatus` = 0 (FullyDecrypted), `EncryptionPercentage` = 0, `ProtectionStatus` = 0.
- **Test of 2026-10-19:** the action found automatic device encryption in progress on both editions: Home 6% encrypted, Pro 78% encrypted (local account). Observation: in this test automatic device encryption was running on the Home and Pro VMs, and the progress at the moment of the action varies between runs. MS: encryption starts in OOBE, and protection is armed only after signing in with a Microsoft/Entra account.

## Detection and undo
No detection (`kind=action`). **No undo** (no journal): decryption has no reverse in the tool; encrypting again is a separate user decision in Windows Settings (including new key protectors). The only evidence of the effect is the verification: exit code 0 only when `ConversionStatus` after `Decrypt` is 3 or 0.

## Risks and warnings
- `risk=caution`. Word for word from MS: "Calling the Decrypt method leaves data unprotected."; after decryption finishes, all key protectors on the volume are removed.
- Warnings in the catalog: "A decrypted drive doesn't protect your data if the computer is stolen." and "DSOptimizer can't undo this. You turn encryption back on in Windows Settings." Notes in the catalog: "Decryption runs in the background, even after a restart, and can take a while." and "Windows may encrypt the drive again, for example if your company or school requires it."
- No undo; the action doesn't wait for the end (progress: the next run or Settings).
- Auto-unlock keys of other drives (0x80310029): `Failed`, the action doesn't remove them. By hand: `Clear-BitLockerAutoUnlock`, if it's a deliberate decision.
- Without `sec.bitlocker-prevent-auto`, device encryption may start again (not measured; MS doesn't describe this). A company or school policy may require encryption or encrypt the drive again.
- Confirmation in the UI before running; the CLI doesn't ask.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version, on Pro on 2026-10-19 only after a fix to the test (below).
- 2026-10-19, first run (build 26300.9457): the action started decryption on both editions (`Executed`; Home 6% encrypted, Pro 78%). **Passed** on Home, **Failed** on Pro: the test required status 0 on Pro, and the verification gave 3. This was a bug in the test (it assumed a stable BitLocker state on the VM), not in the action.
- 2026-10-19, rerun after the test was fixed (build 26300.9457): **Passed** on Home (78% encrypted) and Pro (76%).
- **Passed** here means that `GetConversionStatus` returned `ReturnValue` 0 and `ConversionStatus` was 3 or 0, so decryption is in progress or has finished.

Encrypted drive path: a real `Decrypt` exercised on the VM on BOTH editions (Home and Pro), because automatic device encryption runs there after the checkpoint starts; we don't do our own encryption in the VM (a settled decision).

**Not checked on the VM:** a fully encrypted drive (`ConversionStatus` = 1), one that's already decrypted (0), one with paused encryption (4), resuming decryption (3, 5), or the code `0x80310029`. The end of decryption wasn't observed (the test also passes while it's in progress). The states and the code listed here are covered only by unit tests, without the real command.
