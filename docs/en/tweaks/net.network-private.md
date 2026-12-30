<!-- source: docs/tweaks/net.network-private.md sha256: ebbe16af280cfb6642737d0e05e160980c295cb2c49f445ec96b1c6408da2a41 -->

# net.network-private – Change the active network from public to private

## Verdict for 26H2
In the program as an action, risk: caution, in a limited form. Only **active `Public` profiles** are changed (never `DomainAuthenticated`, `Private` or profiles without connectivity; the previous version changed **all** profiles). When there's no such profile, the action ends with an error and a message ("Failed"), not a green `Executed` with no effect.

The action has no detection, journal or undo. The only evidence of the effect is the **verification** of the category after the change (exit code 0 only when every changed profile is now `Private`).

## What it changes
- The script (PowerShell 5.1) reads `Get-NetConnectionProfile`, selects profiles with `NetworkCategory` = `Public` and `IPv4Connectivity` or `IPv6Connectivity` ≠ `Disconnected`, and for each one calls `Set-NetConnectionProfile -InputObject <profile> -NetworkCategory Private`. Then it reads the profiles again and checks the category of each changed one (matched by `InterfaceIndex` and `Name`).
- Comparisons use the **enum name** (`[string]$p.NetworkCategory -eq 'Public'`), not the number or formatted language-dependent text. Enum names aren't translated; a profile with a raw number instead of a name wouldn't be treated as `Public` (the script refuses rather than guess a numbering that MS hasn't published for the `MSFT_NetConnectionProfile` class).
- The action's result gives, for each changed profile, the name, interface alias, index and previous category, plus a ready hint for manual undo (`-InterfaceIndex <n> -NetworkCategory Public`).
- No active `Public` profile (including an empty `Get-NetConnectionProfile` result): an error with the message "no active connection with the public network profile – nothing was changed", exit code 1, nothing changed.
- Doesn't touch: `DomainAuthenticated` (MS: "You cannot set the DomainAuthenticated type by using this cmdlet"), `Private` profiles, profiles without connectivity, the firewall, services, the registry.

## Sources
- https://learn.microsoft.com/en-us/powershell/module/netconnection/set-netconnectionprofile – MS Learn, accessed 2026-10-18: `-NetworkCategory` (`Public`, `Private`, `DomainAuthenticated`), `-InputObject`, filters; "Private": "Your PC is discoverable and can be used for printer and file sharing if you set it up", "Public": "Your PC is hidden from other devices on the network and can't be used for printer and file sharing"; "You cannot set the DomainAuthenticated type by using this cmdlet".
- https://learn.microsoft.com/en-us/powershell/module/netconnection/get-netconnectionprofile?view=windowsserver2025-ps – MS Learn, accessed 2026-10-18: reading profiles, `NetworkCategory`, `IPv4Connectivity`, `IPv6Connectivity`, `InterfaceIndex`.
- https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/ – MS Learn (updated_at 2026-10-08), accessed 2026-10-18: firewall profiles (domain/private/public), rules per profile, Private can be set manually, Public is the default profile for unidentified networks; `Get-NetConnectionProfile`/`Set-NetConnectionProfile` to change the category. The wording "networks at home or work, where you know and trust the people and devices on the network" for Private.
- Hint (only from a search engine summary, not from the full page): MS Q&A threads about the "not found" error with `Set-NetConnectionProfile` filters and about "Provider load failure" when reading `MSFT_NetConnectionProfile` through .NET WMI; hence reading with a cmdlet in PowerShell, not with the CIM class from C#.
- MS Learn has no reference page for the `MSFT_NetConnectionProfile` class (namespace `root\StandardCimv2`, numeric `NetworkCategory` values); that's why the script doesn't depend on numbers.
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (build 26300.9457, 2026-10-18; both the same): `Get-NetConnectionProfile` returns **0 objects, without errors**; `Get-NetAdapter` shows one Ethernet adapter (Microsoft Hyper-V Network Adapter) in the `Disconnected` state; the CIM class `MSFT_NetConnectionProfile` in `root\StandardCimv2` is available and empty. The `NetworkCategory` value (enum name or number) and `IPv4Connectivity` **weren't observed** (no objects to read).

## Detection and undo
No detection (`kind=action`). **No undo** (no journal): the action prints the previous category and interface index of each changed profile, and you restore the category by hand with the official cmdlet: `Set-NetConnectionProfile -InterfaceIndex <index> -NetworkCategory Public`. If the change of one of several profiles fails or the verification doesn't confirm it, the error message also lists the profiles already changed (with the previous category), so you have what you need to undo them.

## Risks and warnings
- `risk=caution`. Word for word from MS: Private = "networks at home or work, where you know and trust the people and devices on the network"; in Private "Your PC is discoverable and can be used for printer and file sharing if you set it up". On someone else's network (café, hotel, someone else's office), this lowers protection. Windows Defender Firewall switches to the Private profile rules; MS doesn't list on the overview page which rules are then turned on, so the tool doesn't promise specific effects.
- Warning in the catalog: "Only on a trusted home or work network. On café, hotel or other people's networks, it weakens the computer's protection."
- The "Network List Manager Policies" policy (hint from MS Q&A) can block the category change; the behavior of `Set-NetConnectionProfile` under it isn't checked.
- Confirmation in the UI before running.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version, but only for the path without a network.
- Details from 2026-10-18, Home and Pro: the VM has no network profile, so the action ended with code 1 and the result `Failed`, with the message "no active connection with the public network profile – nothing was changed". It changed nothing. This is the only path that can be checked on these VMs.
- The real change of a `Public` profile → `Private`: **Skipped** on each version (no network on the VM).

**Not tested on the VM: no network.** Not checked: the change of a real profile, reading `NetworkCategory` and `IPv4Connectivity` as enum names on a real profile (assumption: PowerShell gives the English name; if it didn't, the script would end with the message "no active connection…" instead of changing anything), the firewall behavior after the change, or the behavior under a policy. The network effect (computer visibility, firewall rules) is outside the scope of the VM tests.
