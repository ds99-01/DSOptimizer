<!-- source: docs/tweaks/net.ipv6-disable.md sha256: 925f2bc0c0a4079c0798ef6da542d77dbf6fbe3d5a101afd75f0f7fb471b003a -->

# net.ipv6-disable – Turn off IPv6

## Verdict for 26H2
In the program as a setting, risk: experimental, with warnings based on the MS documentation. The value 0xFF is documented ("IPv6 disabled"), but MS explicitly doesn't recommend disabling IPv6 and recommends Prefer IPv4 (`net.ipv6-prefer-ipv4`) instead. The description from the previous version ("relieves DNS", "speeds up name resolution") and the warnings about Intune/DirectAccess have no MS source, so they don't go into the catalog.

## What it changes
- `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters`, value `DisabledComponents`, **DWord**: none -> `0xFF` (255). `scope=machine`, written through the registry API in C#, no script.
- The value `0xFFFFFFFF` isn't used: MS writes that it delays system startup by five seconds, and that the correct value is 0xFF.
- The change takes effect after a restart (MS), so `requiresReboot=true`.
- The same registry value is written by `net.ipv6-prefer-ipv4` (0x20); the items are marked as conflicting with each other (the `conflicts` field, enforced by the engine on Apply).

## Sources
- https://learn.microsoft.com/en-us/troubleshoot/windows-server/networking/configure-ipv6-in-windows – MS, accessed 2026-10-18: 255 / 0xFF / `1111 1111` = IPv6 disabled (max); "We don't recommend that you disable IPv6 or IPv6 components or unbind IPv6 from interfaces. If you do, some Windows components might not function"; "You cannot completely disable IPv6… you will still be able to run ping `::1`"; the adapter's IPv6 checkbox doesn't change state (expected behavior); 0xffffffff -> startup delayed by five seconds; "Values other than 0 or 32 causes the Routing and Remote Access service to fail"; restart required.
- Reading from 26H2 Home and Pro VMs, 2026-10-18.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (build 26300.9457), 2026-10-18 (Home = Pro):
- The `Tcpip6\Parameters` key exists, and **`DisabledComponents` doesn't exist** (none, not DWORD 0). Hence `original` = `<RemoveEntry>`.
- `Get-NetAdapterBinding -ComponentID ms_tcpip6`: 1 binding (Ethernet), `Enabled` = true. The binding description is in Polish, so it isn't used for detection.

## Detection and undo
- Detection: registry only, by equality: exactly DWORD 0xFF -> `Applied`; 0xFFFFFFFF, 0x20 and any other value or none -> `NotApplied`. There's no check of the real state of the stack (MS gives no documented reading for that; the adapter checkbox doesn't change), so `Applied` means "value set as MS describes".
- Undo: restores the value from the journal snapshot; if there was no value, it deletes it (it doesn't write 0). Without an entry in the change history, the fallback is `original` = `<RemoveEntry>`; if `net.ipv6-prefer-ipv4` was in effect before the change without an entry in the change history, that setting will be lost.
- Conflict with `net.ipv6-prefer-ipv4` (same registry value): while that item has an active entry in the change history, Apply of this one is refused (`Refused`, with no write at all); that item has to be undone first, after which Apply succeeds (engine tests on test doubles). Undo of this item without its own entry in the change history is refused in the same way, so as not to overwrite the other item's value. If the change history can't be read, Apply ends with `Failed` without writing. Limitation: a `DisabledComponents` value set by hand outside the tool isn't detected as a conflict (apply overwrites it, and undo restores it from the snapshot).

## Risks and warnings
- `risk=experimental`.
- Warnings in the catalog: "Microsoft doesn't recommend turning off IPv6: some Windows features may stop working, such as the Routing and Remote Access service." and "Requires a computer restart."
- MS recommends Prefer IPv4 instead of disabling. The Routing and Remote Access service stops working at values other than 0 and 32; `::1` still responds, and the adapter's IPv6 checkbox doesn't change.
- Conflict with `net.ipv6-prefer-ipv4`: described in "Detection and undo".
- No performance promises.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-18 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-18, the same on Home and Pro: before the change `NotApplied` (no value), after apply `Applied` (DWORD 255 = 0xFF), after a real restart still `Applied`, after undo and a second restart `NotApplied`. The final state was the same as before the change: the value is absent, the `Tcpip6\Parameters` key stayed.
- The test checks only the registry value and its persistence after a restart. MS doesn't define a reading of the stack state at 0xFF or what `Get-NetPrefixPolicy` looks like then, and the adapter checkbox doesn't change.
- **Not checked:** the effect on Windows components and traffic (VM without a network), startup time, the behavior of services that depend on IPv6.
