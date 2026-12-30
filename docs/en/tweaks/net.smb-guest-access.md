<!-- source: docs/tweaks/net.smb-guest-access.md sha256: bb210ec361b7aa7c38ab1b21876c153a7e0bd0cf27a57ec2f3427ee457940c0d -->

# net.smb-guest-access – Allow guest logons to network shares

## Verdict for 26H2
In the program as a setting, risk: caution, in a limited form. The mechanism is documented by Microsoft (`Set-SmbClientConfiguration -EnableInsecureGuestLogons`, the "Enable insecure guest logons" policy), but MS explicitly advises against enabling guest access. The item lowers the security of the computer, so the warnings are based on the MS documentation. The description from the previous version ("computers visible on the network") doesn't go in: MS doesn't link guest access with the visibility of computers on the LAN. The guest and signing settings are separate items (`net.smb-signing-client-off`); discovery services, NetBIOS, the network profile and the SMB server side don't go in (no MS evidence that they're needed).

## What it changes
- Registry (`registry[]`, written through the C# API): `HKLM\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters`, value `AllowInsecureGuestAuth`, **DWord**, `1`. `scope=machine`, no `requiresReboot` (a write through the registry API is visible in `Get-SmbClientConfiguration` without a restart: confirmed by the VM run of 2026-10-18, see "VM test"). The path and type were established by a reading on the VM after a change with the official cmdlet `Set-SmbClientConfiguration -EnableInsecureGuestLogons` (MS Learn doesn't give the key, see Sources).
- Script (`script.detect`): read only, `Get-SmbClientConfiguration`, the Boolean value `EnableInsecureGuestLogons`. The script doesn't write anything.
- Doesn't touch: policies (`Software\Policies\...`), `RequireSecuritySignature`, discovery services, NetBIOS, the network profile, the SMB server.

### Decision: `registry[]` + `script.detect`, not a script alone
The item's state is made up of two readings. The registry entry is what the tool wrote (and what it can undo), and the cmdlet reading is the effective state. `Applied` only when both match, `NotApplied` when neither does, and a mismatch gives `Partial`. An apply after which the state isn't `Applied` isn't reported as a success (the registry is rolled back). The behavior under an actual policy (for example Group Policy) hasn't been checked: if `Get-SmbClientConfiguration` doesn't take the policy into account, the item may show a match despite the policy. Only the effect of one policy value on the cmdlet reading was measured (see "Detection and undo"); the item itself wasn't checked on a VM with a policy set.

## Sources
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/enable-insecure-guest-logons-smb2-and-smb3 – MS Learn, accessed 2026-10-18 (ms.date 2025-08-13): by default the SMB2/3 client doesn't allow guest access; enabling it: the "Enable insecure guest logons" policy or `Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -Force`; warnings: spoofed server without a credentials prompt, ransomware, AitM attacks, "We recommend that you don't enable insecure guest logons", "Guest logons don't support standard security features such as SMB signing and SMB encryption". The page **doesn't give** the name or path of the registry key and doesn't say what the Windows 11 Home default is.
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-signing – MS Learn, accessed 2026-10-18: "Requiring SMB signing also disables guest access to shares. In these cases, you must disable SMB signing manually to restore access for guest accounts."
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-security-hardening – MS Learn, accessed 2026-10-18: Windows 11 Pro doesn't allow guest access by default; signing required by default since 24H2.
- https://learn.microsoft.com/en-us/powershell/module/smbshare/set-smbclientconfiguration?view=windowsserver2025-ps – MS Learn, accessed 2026-10-18: the `-EnableInsecureGuestLogons` parameter (Boolean).
- https://learn.microsoft.com/en-us/troubleshoot/windows-client/networking/access-denied-access-smb-file-share – MS Learn, accessed 2026-10-18 (ms.date 2026-07-09): "Do not re-enable insecure guest logons as a fix except as a temporary, risk-accepted workaround".
- Reading from 26H2 Home and Pro VMs, 2026-10-18: name and type of the registry value, default readings, no restart.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs, build 26300.9457, 2026-10-18:

| Reading | Home | Pro |
|---|---|---|
| `Get-SmbClientConfiguration`: `EnableInsecureGuestLogons` | **True** | **False** |
| `Get-SmbClientConfiguration`: `RequireSecuritySignature` | True | True |
| `Parameters\AllowInsecureGuestAuth` in the registry | none | none |
| `Policies\Microsoft\Windows\LanmanWorkstation` | key missing | key missing |

The `LanmanWorkstation\Parameters` key exists on both editions. Conclusion: the default depends on the edition, not on a registry value (its absence means "the edition's default"). On Home, `EnableInsecureGuestLogons` is True by default, on Pro False; with signing required (True on both), a guest connection is blocked anyway according to MS. The MS statement "Home doesn't require signing" wasn't confirmed: signing is required on both (see `net.smb-signing-client-off`).

`Set-SmbClientConfiguration -EnableInsecureGuestLogons $x -Force` writes **DWORD `AllowInsecureGuestAuth`** (1/0) in `LanmanWorkstation\Parameters`, doesn't touch Policies, and a change written with this cmdlet was immediately visible in `Get-SmbClientConfiguration` (without a restart). Restoring with the cmdlet leaves an explicit DWORD where there was no value before (Home: 1, Pro: 0), which is why the tool's undo uses the snapshot and deletes the value instead of setting it explicitly.

## Detection and undo
The state is made up of two signals (see "Decision"), both Boolean, without parsing language-dependent text:
1. Configuration (`registry[]`): `AllowInsecureGuestAuth` = DWORD 1 → `Match`; no value, 0 or another type → `Mismatch`.
2. Effective state (`script.detect`): `EnableInsecureGuestLogons -eq $true` → `Applied`, `$false` → `NotApplied`. A cmdlet error or a response that isn't a Boolean value (`$null`, text, number) ends the script with an error → state `Unknown`, never `Applied`.

Result on a fresh system (not an error, just a consequence of the edition defaults):
- **Pro**: registry `Mismatch` + cmdlet `False` → `NotApplied`; after apply `Applied`.
- **Home**: registry `Mismatch` (no value) + cmdlet `True` → **`Partial`**. This is an honest result: the `EnableInsecureGuestLogons` setting is already True (Home default), but the configuration isn't written explicitly by this tool, and with signing required a guest connection is blocked anyway. Apply writes 1 and gives `Applied`; undo goes back to `Partial`.
- A policy overriding the registry (registry 1, cmdlet `False`) → `Partial`. This is a design assumption that the cmdlet shows the effective value; only unit tests on a model check it. This scenario wasn't measured on a VM.
- **Observation from the VM (2026-10-18, Pro):** the policy value `HKLM\SOFTWARE\Policies\Microsoft\Windows\LanmanWorkstation\AllowInsecureGuestAuth` (DWORD) changes the cmdlet reading: `EnableInsecureGuestLogons` False before → **True** after writing the policy = 1 → False after deleting it; on Home True the whole time (True by default). So the policy affects the cmdlet's view independently of `Parameters\AllowInsecureGuestAuth`. Conclusion (without a separate measurement): with the policy at 1 and no value in `Parameters`, the state is `Partial` (as on a fresh Home), not `Applied`.

Undo: the engine restores `AllowInsecureGuestAuth` from the journal snapshot (the previous value or its absence); if there was no value, it deletes it (`<RemoveEntry>`), and the `Parameters` key existed before apply and stays. `original` in the catalog = `<RemoveEntry>`.

**Without an entry in the change history** (undo to defaults) the item deletes the `AllowInsecureGuestAuth` value, so the edition's default comes back (Home: `EnableInsecureGuestLogons` True, Pro: False). This doesn't lower protection below the Windows default. The return to the default after the value is deleted was confirmed by the VM run of 2026-10-18, but the discriminating evidence is only on Pro, because on Home both no value and the value 1 give the reading True. **Not checked:** apply/undo behavior under Group Policy or after a restart (only the policy's effect on the cmdlet reading was measured, described above).

## Risks and warnings
- `risk=caution`. Warnings in the catalog: "Microsoft advises against this: a fake server on the network can take over the connection without asking for a password." and "Data sent this way isn't encrypted." Note in the catalog: "Without the "Don't require SMB signing on the client" item, Windows usually still blocks the guest."
- Basis – MS quotes: "enabling guest logons can pose a security threat" – a spoofed server without a credentials prompt, ransomware, AitM; "We recommend that you don't enable insecure guest logons."; "Guest logons don't support standard security features such as SMB signing and SMB encryption".
- On Windows 11 24H2 Pro/Enterprise/Education, allowing guest access alone isn't enough: "Requiring SMB signing also disables guest access to shares". On a fresh 26H2, client signing is required on Home and Pro (VM reading), so a guest connection also needs `net.smb-signing-client-off`. The second item you need weakens protection even more.
- No promise of computer visibility on the LAN. Solution preferred by MS: credentials.
- On Home, the item initially shows `Partial` (see Detection).

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18. Pro: before the change `NotApplied`, after apply `Applied` (DWORD 1), after undo `NotApplied`. Home: before the change `Partial`, after apply `Applied`, after undo `Partial` (reason in "Detection and undo"). The final state was the same as before the change: the value is absent, the `Parameters` key stayed.
- The registry write is visible in `Get-SmbClientConfiguration` right away, without a restart, and after the value is deleted the cmdlet goes back to the edition's default. The result on **Pro** proves this (False before the change, True after apply, False after undo). On Home the reading was True in every state, so on its own it proves nothing.
- Effect on the local network: **Skipped** on each version (no network and no SMB server on the VM).
- **Not tested on the VM: no network and no SMB server.** Not checked: the effect on the LAN (guest connection, computer visibility), persistence after a restart, and the behavior of the item itself (apply/undo/detection) under Group Policy.
