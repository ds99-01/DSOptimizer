<!-- source: docs/tweaks/sec.bitlocker-prevent-auto.md sha256: 7cefc1f3282a252613371a90678abadca59219efd0449a59079adce3ad6df25b -->

# sec.bitlocker-prevent-auto – Block automatic drive encryption (BitLocker)

## Verdict for 26H2
In the program as a setting, risk: caution. The mechanism and the value type are explicitly documented by MS (a document for OEMs), but **the effect on a running system isn't described**. Automatic encryption starts in OOBE, so the item doesn't decrypt the drive, and the documentation doesn't say whether it stops encryption that has already started. The item description promises only writing the value that MS gives as the block. Decrypting the drive is a separate action, `sec.bitlocker-decrypt-c`.

**Warning – license:** MS writes that turning off device encryption outside the OEM scenario "is prohibited as it violates the Windows 11 licensing requirements" (full quote below). The sentence appears in a document "for OEMs", so it applies to manufacturers; for the end user, Windows has a "Device encryption" toggle in Settings. This is an interpretation, not legal advice.

## What it changes
- `HKLM\SYSTEM\CurrentControlSet\Control\BitLocker`, value `PreventDeviceEncryption`, **DWord**: none -> `1`. `scope=machine`, written through the registry API in C#, no script. No `requiresReboot` (MS says nothing about a restart; the effect concerns a future OOBE/initialization of device encryption).
- Doesn't touch BitLocker volumes or services; doesn't decrypt anything.

## Sources
- MS Learn, "BitLocker drive encryption in Windows 11 for OEMs" (ms.date 2023-04-26, page updated 2025-08-12): https://learn.microsoft.com/en-us/windows-hardware/design/device-experiences/oem-bitlocker
  - "BitLocker automatic device encryption starts during Out-of-box (OOBE) experience. However, protection is enabled (armed) only after users sign in with a Microsoft Account or an Azure Active Directory account. Until that, protection is suspended and data is not protected. BitLocker automatic device encryption is not enabled with local accounts".
  - Section "Disable BitLocker automatic device encryption": "OEMs can choose to disable device encryption and instead implement their own encryption technology on a device. Disabling encryption outside of this scenario is prohibited as it violates the Windows 11 licensing requirements and the Windows 11 *secure by default* principle."
  - Mechanism: Unattend `PreventDeviceEncryption` = True or "update the HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\BitLocker registry key: Value: PreventDeviceEncryption equal to True (1)." Further: "We do not recommend setting this registry key on devices with Recall feature."
- MS Learn, Unattend "PreventDeviceEncryption" (ms.date 2017-05-02): values `false` (default, encrypts automatically) / `true`; "These settings only apply to Windows 8" (page not updated; the OEM page from 2025 still points to this setting for Windows 11): https://learn.microsoft.com/en-us/windows-hardware/customize/desktop/unattend/microsoft-windows-securestartup-filterdriver-preventdeviceencryption
- The ElevenForum thread (same value) is a hint, not evidence.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (build 26300.9457, 2026-10-18; both the same):
- The key `HKLM\SYSTEM\CurrentControlSet\Control\BitLocker` **exists** on Home and Pro (subkeys including `AutoDE`, `PcrMon`, `RecoveryPasswordRotation`, `Telemetry`; Home also has `KeyBackupMonitor`), with no values directly in the key.
- `PreventDeviceEncryption`: **`Exists=false`** on Home and Pro (the value doesn't exist; that's different from the value `0`). Hence `original` = `<RemoveEntry>` is confirmed by the reading, and the system key `Control\BitLocker` survives undo (undo deletes only our value).
- The **DWord** type follows from the MS text ("PreventDeviceEncryption equal to True (1)", Sources section). The VM reading after writing through the registry API shows only the type of our own write, so it isn't independent evidence of the type.
- **Discrepancy between MS and the observation:** MS writes that automatic encryption "is not enabled with local accounts", yet on the VMs with a local account it was in progress on Home and Pro. You mustn't conclude from this that the item is unnecessary with a local account.
- State observed on a fresh VM (local account): automatic device encryption was **in progress** on Home and Pro, and the progress varied between runs. 2026-10-18: Home `ConversionStatus` = 2 (EncryptionInProgress), 78%, `ProtectionStatus` = 0 (Off), 0 protectors; Pro `ConversionStatus` = 0, 0%. 2026-10-19: Home 6% encrypted, Pro 78% encrypted. According to MS, encryption starts in OOBE, and protection is armed only after signing in with a Microsoft/Entra account. This is only an observation: we don't draw conclusions from it about how this value works.

## Detection and undo
- Detection: registry only, by equality: exactly DWORD `1` -> `Applied`, another value or none -> `NotApplied`. This is honest, because the item promises only writing the value; the real effect (whether encryption turns on) isn't detected.
- Undo from the journal restores the snapshot from before the change: a value that existed (for example `0`) comes back; if there was no value, it's deleted (it doesn't write `0`).
- If `PreventDeviceEncryption` = 1 already existed before apply (for example set by the OEM), detection shows `Applied`, and apply ends with `AlreadyApplied` without writing and without an entry in the change history: the tool doesn't take over this value. Undo **without an entry in the change history** (undo to defaults) deletes the value (fallback `original` = `<RemoveEntry>`), including one set outside the tool.

## Risks and warnings
- `risk=caution`.
- Warnings in the catalog: "An unencrypted drive doesn't protect data if the computer is stolen or lost." and "Microsoft's guide for computer manufacturers calls this a Windows license violation and advises against it on devices with Recall." Notes in the catalog: "Microsoft doesn't describe whether the block works on a system you already use." and "Your company or school may require encryption."
- The full MS quotes are in the "Sources" section: the license outside the OEM scenario, and not recommended with the Recall feature.
- The item doesn't decrypt the drive (that's what `sec.bitlocker-decrypt-c` is for). MS describes the value as a block on automatic encryption at the first start (OOBE), and the effect on a running system isn't described.
- No promises of protection or performance.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-19 (Polish Windows) and 2026-11-05 (Polish and English Windows): writing and undoing the value **Passed** on each version.
- Details from 2026-10-19 (build 26300.9457), Home and Pro: before the change `NotApplied`, after apply `Applied` (DWORD `PreventDeviceEncryption` = 1), after undo `NotApplied`. The final state was the same as before the change: the value was deleted, the `Control\BitLocker` key stayed.
- The effect "encryption doesn't start": **Skipped** on each version. It requires a new OOBE with a Microsoft account, and the VM has a local account and a checkpoint after OOBE.
- **Not tested on the VM:** the effect of the value (whether automatic encryption doesn't start in OOBE).
