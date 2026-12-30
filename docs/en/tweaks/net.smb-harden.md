<!-- source: docs/tweaks/net.smb-harden.md sha256: 10e1224309d5d08d867d7051f8efc1412a3af2eb61e4d0f0542a1dfb5c42af0a -->

# net.smb-harden – Turn off guest logons and require SMB signing

## Verdict for 26H2
In the program as an action, risk: caution, in a limited form. It covers only the SMB client. The action sets two SMB client settings to the values Microsoft gives as secure: insecure guest logons off, signing required. The `lan_panic` item from the previous version did more (all network profiles to Public, stopping discovery services, NetBIOS), which Microsoft doesn't describe as hardening, so we don't carry it over.

The action has no detection, journal or undo. The only evidence of the effect is the **verification** in the script itself: when it doesn't match the expected values, the script ends with code ≠ 0 and the engine returns `Failed` with a message, not a green `Executed`.

## What it changes
- The script (PowerShell 5.1) calls `Set-SmbClientConfiguration -EnableInsecureGuestLogons $false -RequireSecuritySignature $true -Force`, and then reads the Boolean values `EnableInsecureGuestLogons` and `RequireSecuritySignature` from `Get-SmbClientConfiguration`.
- Effect in the registry (measured on the VM after the same cmdlet): DWORD `AllowInsecureGuestAuth` = 0 and `RequireSecuritySignature` = 1 in `HKLM\SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters`. The cmdlet writes them; the script doesn't touch the registry directly.
- Verification: both values must be of type bool and equal to the expected ones (guest `False`, signing `True`). No Boolean value (cmdlet error, `$null`, text) or a mismatch = exception, exit code 1 and a message ("Verification doesn't match the expected values: …").
- Doesn't touch: the SMB server (`Set-SmbServerConfiguration`), discovery services (`fdPHost`, `FDResPub`, `SSDPSRV`), NetBIOS, the network profile, policies.

## Sources
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-signing – MS Learn, accessed 2026-10-18: `Set-SmbClientConfiguration -RequireSecuritySignature $true` ("Control SMB signing behavior"), verification with `Get-SmbClientConfiguration`. The page says that Windows 11 24H2 Home doesn't require signing.
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/smb-security-hardening – MS Learn, accessed 2026-10-18: since Windows 11 24H2 all SMB connections must be signed by default (no distinction between editions). **Microsoft's texts contradict each other about Home; the measured data wins** (see below).
- https://learn.microsoft.com/en-us/windows-server/storage/file-server/enable-insecure-guest-logons-smb2-and-smb3 – MS Learn, accessed 2026-10-18: "Windows disables insecure guest logons by default" (Windows 11 Pro/Enterprise/Education), "We recommend that you don't enable insecure guest logons."
- https://learn.microsoft.com/en-us/powershell/module/smbshare/set-smbclientconfiguration?view=windowsserver2025-ps – MS Learn, accessed 2026-10-18: `-EnableInsecureGuestLogons`, `-RequireSecuritySignature`, `-Force`.
- https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-10/security/threat-protection/security-policy-settings/microsoft-network-client-digitally-sign-communications-always – MS (archive), accessed 2026-10-18: "Best practice: Enable Microsoft network client: Digitally sign communications (always)".
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs, build 26300.9457, 2026-10-18:

| Reading | Home | Pro |
|---|---|---|
| `EnableInsecureGuestLogons` (`Get-SmbClientConfiguration`) | **True** | **False** |
| `RequireSecuritySignature` (`Get-SmbClientConfiguration`) | True | True |
| `Parameters\AllowInsecureGuestAuth` in the registry | none | none |
| `Parameters\RequireSecuritySignature` in the registry | none | none |

Conclusion for this action: on **Pro**, the target state (guest False, signing True) is already the default, so the action only writes explicit values to the registry. On **Home**, signing is also already True, so the only real change is turning off guest access (from True to False): this tightens the Home default rather than restoring it. The MS Learn sentence saying that Home doesn't require signing **wasn't confirmed** on the VM (it also contradicts "SMB security hardening").

## Detection and undo
No detection (`kind=action`): there's no status row in the UI, and running it again always does the write and the verification. The only evidence of the effect is the exit code and the message, for example "SMB client: EnableInsecureGuestLogons = False, RequireSecuritySignature = True (verification matches).".

**No undo** (by design, no journal). By hand, with Microsoft's official cmdlet, for example `Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -RequireSecuritySignature $false -Force` (only for the values you want to restore; the edition defaults are in the table above). The cmdlet leaves explicit DWORDs in the registry (measured on the VM: after `Set-SmbClientConfiguration` the value doesn't go back to "none").

**Interaction with `net.smb-guest-access` and `net.smb-signing-client-off`** (tweaks with a journal, same registry key): the action overwrites their state. If one of them was applied, undoing it later restores the journal snapshot from before it was applied (the previous value or no value), which removes the hardening. The engine doesn't detect this; the warning in the catalog says so explicitly.

## Risks and warnings
- `risk=caution`. Warnings (consistent with the `warnings` field in the catalog): "Old NAS devices and network drives without signing, or that only let guests in, may stop connecting." and "Undoing the guest logon or SMB signing item later removes this protection."
- No undo; the command for manual undo is in "Detection and undo". The action also overwrites the state of SMB items applied earlier.
- Microsoft: "Windows disables insecure guest logons by default" and "We recommend that you don't enable insecure guest logons." On Home, turning off guest access is a change from the default state.
- Signing is already True on both editions, but enforcing it can block connections to devices without signing (`STATUS_INVALID_SIGNATURE`, "security policies block unauthenticated guest access").
- The scope is the SMB client only.
- The behavior under a policy (Group Policy) is not checked, on a VM either. The action is meant to end with `Failed` when the verification doesn't match, but it wasn't checked whether `Get-SmbClientConfiguration` takes the signing policy into account; if it doesn't, the action may report `Executed` despite a policy that still overrides this setting. The cmdlet does take the guest logon policy into account (reading on Pro in `net.smb-guest-access.md`).
- The effect on the local network isn't measured.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, Home and Pro: the action ended with `Executed` and a matching verification. A separate reading, independent of the action script, showed guest `False` and signing `True`, and the registry DWORDs 0 and 1.
- After the test the values were restored, and the cmdlet reading matched the edition default (Home: guest True, Pro: False; signing True). This reading doesn't prove, however, that deleting the DWORDs alone brings the defaults back, because they had been set with the cmdlet first. Stronger evidence comes from `net.smb-guest-access` (Pro) and `net.smb-signing-client-off` (Home and Pro).
- **Not tested on the VM: no network and no SMB server.** Not checked: connections to a server that requires or doesn't support signing, guest connections, behavior under a policy.
