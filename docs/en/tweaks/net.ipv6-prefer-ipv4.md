<!-- source: docs/tweaks/net.ipv6-prefer-ipv4.md sha256: c0b188234aebf238dadd68f81b8810d58312b56691131f77f989ddb4d8284e07 -->

# net.ipv6-prefer-ipv4 – Prefer IPv4 over IPv6

## Verdict for 26H2
In the program as a setting, risk: caution. The value 0x20 is explicitly documented by MS as "Prefer IPv4 over IPv6" and recommended instead of disabling IPv6. The network effect (address order in traffic) isn't measured, because the VMs have no network. Full disabling is a separate item, `net.ipv6-disable`.

## What it changes
- `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters`, value `DisabledComponents`, **DWord**: none -> `0x20` (32). `scope=machine`, written through the registry API in C#, no script.
- According to MS, the value is a bit mask; 0x20 = only the PreferIpv4 bit. The change takes effect after a restart (MS: "You must restart your computer for these changes to take effect"), so `requiresReboot=true`.
- The same registry value is written by `net.ipv6-disable` (0xFF). The items are marked in the catalog as conflicting with each other (the `conflicts` field, enforced by the engine on Apply).

## Sources
- https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/configure-ipv6-in-windows – MS, accessed 2026-10-18: `DisabledComponents` REG_DWORD, min 0x00 (default), max 0xFF; "Prefer IPv4 over IPv6" = 32 / 0x20 / `xx1x xxxx`, "Recommended instead of disabling IPv6"; restart required; "Values other than 0 or 32 causes the Routing and Remote Access service to fail" (0x20 is an allowed value).
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (build 26300.9457), 2026-10-18 (Home = Pro):
- The `Tcpip6\Parameters` key exists (subkeys `Interfaces`, `Winsock`), and **`DisabledComponents` doesn't exist** (none, not DWORD 0). Hence `original` = `<RemoveEntry>`.
- `Get-NetPrefixPolicy` works without a network (9 entries): `::ffff:0:0/96` has precedence **35**, `::/0` has **40**, so by default IPv6 wins over IPv4.

## Detection and undo
- Detection: registry only, by equality: exactly DWORD 0x20 -> `Applied`, any other value or none -> `NotApplied`. The engine has no bit masks, so for example 0x21 (the Tunnel bit also set) is `NotApplied`; apply overwrites the whole value, and the journal snapshot keeps the previous one (undo restores it). The real effect (address order) isn't detected by the catalog.
- Undo: restores the value from the journal snapshot; if there was no value, it deletes it (it doesn't write 0). Without an entry in the change history, the fallback is `original` = `<RemoveEntry>` (the fresh 26H2 state measured on the VMs).
- Additional test on the VM: after a restart, `Get-NetPrefixPolicy` should show a higher precedence for `::ffff:0:0/96` than for `::/0`. The criterion comes from the MS page "Configure IPv6 for advanced users" ("The '::ffff:0:0/96' prefix should have a higher precedence than the '::/0' prefix"), not from an independent traffic measurement. The result is in the "VM test" section.
- Conflict with `net.ipv6-disable` (same registry value): while that item has an active entry in the change history, Apply of this one is refused (`Refused`, with no write at all); that item has to be undone first, after which Apply succeeds (engine tests on test doubles). Undo of this item without its own entry in the change history is refused in the same way, so as not to overwrite the other item's value. If the change history can't be read, Apply ends with `Failed` without writing. Limitation: a `DisabledComponents` value set by hand outside the tool isn't detected as a conflict (apply overwrites it, and undo restores it from the snapshot).

## Risks and warnings
- `risk=caution`.
- Warning in the catalog: "Requires a computer restart."
- The whole value is written: bits other than 0x20 are overwritten, and only exactly 0x20 is recognized.
- Conflict with `net.ipv6-disable`: described in "Detection and undo".
- The impact on traffic and apps isn't measured (VM without a network).
- No promises of performance or faster DNS.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, the same on Home and Pro: before the change `NotApplied` (no value), after apply `Applied` (DWORD 32 = 0x20), after a real restart still `Applied`, after undo and a second restart `NotApplied`. The final state was the same as before the change: the value is absent, the `Tcpip6\Parameters` key stayed.
- Address order according to `Get-NetPrefixPolicy`: before the change the precedence of `::ffff:0:0/96` is 35 and that of `::/0` is 40; after apply and a restart the first is higher than the second, and after undo and a second restart it is lower again. The report doesn't store the specific values after apply. This confirms the behavior of `Get-NetPrefixPolicy`, not an effect on traffic.
- **Not checked:** the actual preference for IPv4 in traffic (VM without a network), the behavior on hardware with working IPv6.
