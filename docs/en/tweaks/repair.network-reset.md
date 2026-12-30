<!-- source: docs/tweaks/repair.network-reset.md sha256: 4fe2226908598fb13cdc0c21636fbb7c5039e856b547eae92c1732fac768bdad -->

# repair.network-reset – Reset network settings

## Verdict for 26H2
In the program as an action, risk: caution. It requires a restart. `netsh winsock reset` and `netsh int ip reset` work on 26H2 Home and Pro, but the effect shows only after a restart, and on a fresh system `netsh int ip reset` always ends with code 1 and one access denial on a protected key. That's why the result isn't judged by "code ≠ 0 = error", but by the measured pattern (below).

## What it changes
The script runs, in this order:
1. `Get-NetIPConfiguration` – the IP configuration of each adapter goes to the result and to the log: alias, IPv4 with mask, gateway, DNS, DHCP yes/no. A read error = `Failed` without any change.
2. `netsh winsock reset` – code ≠ 0 = `Failed` with the output; the next commands don't start.
3. `netsh int ip reset` – the result is judged by the rule below.
4. `Clear-DnsClientCache`.

An error after a successful `netsh winsock reset` (steps 3–4) ends the message with the sentence: "Winsock has already been reset – restart the computer; the IP configuration from before the reset is in the log file." The copy of the IP configuration from step 1 is in the log even after a failure.

Message after a success: "The commands succeeded. Takes effect after the computer restarts. The IP configuration from before the reset is above and in the log file."

**Rule for judging `netsh int ip reset`** (VM measurement): code 0 = success. Code 1 **and** exactly one line ending with `failed.` **and** "Odmowa dost…" or "Access is denied" in the next non-empty line **and** all other `Resetting …` entries ending with `OK!` = success with the note "One entry protected by the system denied access – this is normal on Windows 11, the rest was reset." Any other case (another code, more than one `failed`, another message, no denial) = `Failed` with the output.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22, from the Administrator account outside the user session (session 0) and in the signed-in user's session.
- ACL reading (Home): 6 subkeys of `HKLM\SYSTEM\CurrentControlSet\Control\Nsi` can't be opened for writing by the Administrator (among others `{eb004a00-9b1a-11d4-9123-0050047759bc}\26` and `\4`) – the factory state of a fresh system. Which of them the netsh denial concerns couldn't be confirmed (`netsh int ip reset <file>` doesn't create a log file on 26H2).
- The MS documentation (the `netsh` command pages) was not checked; the evidence is the VM test. The restart requirement is confirmed by the tool's own message: "You must restart the computer in order to complete the reset." The behavior on 26H2 comes only from the measurement.

## Defaults on a fresh 26H2
- `netsh winsock reset`: code 0, "Sucessfully reset the Winsock Catalog. You must restart the computer in order to complete the reset."
- `netsh int ip reset`: code 1, 34 entries, 33 × "Resetting …, OK!" and one "Resetting , failed." with "Odmowa dostępu." (Access is denied.) in the next line, and at the end "Restart the computer to complete this action." From the 20th entry on, the names are empty.
- Reading 2026-10-22, Home and Pro, identical from the Administrator account and in the user session.

## Detection and undo
Not applicable: `kind=action` has no detection or undo. **There's no verification of the effect before a restart:** until the restart, the adapter still has the old address, and the reset of the Winsock catalog and the IP stack takes effect only after a restart. The result says this plainly ("Takes effect after the computer restarts"), and the program shows the "Restart required" banner. The IP configuration from before the reset is in the log, so it can be restored manually.

## Risks and warnings
- `risk=caution`: removes the manual IP configuration and changes the network stack; no undo.
- Warnings in the catalog (also shown in the confirmation window): "A manually set IP address, mask and gateway will be lost. The network adapter will get an address automatically (DHCP)." and "VPN and network programs may need to be set up again." The `requiresReboot` field says that a restart is needed, and no undo follows from `kind=action`.
- Notes in the catalog: "DSOptimizer saves the current IP settings in the log, so you can enter them again by hand." and "Manually set DNS servers stay."
- The measurement was made with the adapter disconnected (netsh wrote `DisableDhcpOnConnect=1` with `EnableDHCP=1`); the case "adapter connected, `EnableDHCP=0`" was not measured.
- The item deliberately doesn't use: `netcfg -d`, `ipconfig /release|/renew`, `netsh winhttp reset proxy`.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-22, Home and Pro, no network: result `Executed` with code 0 and a restart required. The message contained the IP configuration from before the reset, code 0 from `netsh winsock reset` and code 1 from `netsh int ip reset` with the note. After the reset `netsh winsock show catalog` worked.
- **Not checked (to be confirmed on hardware):** the state after a computer restart when this item did the reset, and how it works on a connected adapter with a manual IP address. A restart after the `netsh` commands alone was measured separately (below).

## Observed effect
Method: exit codes and the full `netsh` output, reading the registry `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{GUID}` (`IPAddress`, `SubnetMask`, `DefaultGateway`, `NameServer`) before the reset, right after it and after a VM restart; the IP address and the DNS servers were set manually beforehand.
- **Home** (build 26300.9457, no network), 2026-10-22: `winsock reset` code 0; `int ip reset` code 1 (one access denial, the rest OK). The `IPAddress`, `SubnetMask`, `DefaultGateway` values disappear from the registry right away; the manual address works until the restart, and after the restart the adapter is on DHCP (APIPA, because there's no network). The manual DNS servers (`NameServer`) survived the reset and the restart.
- **Pro** (build 26300.9457), 2026-10-22: the same result as Home, in a repeat without a network. The network results of the first run are invalid (after the reset the adapter didn't get an address from DHCP), so the result is based on the repeat.
