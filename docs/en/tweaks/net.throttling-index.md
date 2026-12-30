<!-- source: docs/tweaks/net.throttling-index.md sha256: 222de860a9e2830a8b7344fb1cfa2a02d717f053e3a6c2bf6c6a2df947fcd4e3 -->

# net.throttling-index – NetworkThrottlingIndex / SystemResponsiveness (not in the program)

## Verdict for 26H2
Not in the program (decision of 2026-10-18): `NetworkThrottlingIndex` has no MS documentation, and `SystemResponsiveness` = 0 from the previous version is treated as 20 according to MS, so it changes nothing.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered (previous version): `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile`, `NetworkThrottlingIndex` = 0xFFFFFFFF and `SystemResponsiveness` = 0 (both DWord).

Reasons for rejection:
- MS (MMCSS): `SystemResponsiveness` is the percentage of CPU guaranteed to low-priority tasks; values below 10 and above 100 are treated as 20. So the zero from the previous version doesn't give "0%", and the documented effect is the default value.
- `NetworkThrottlingIndex` doesn't appear in MS documentation (the MMCSS page doesn't list it). The semantics (10 by default, 0xFFFFFFFF = off) come only from an anonymous community answer, which isn't MS evidence.
- The description from the previous version ("80% bandwidth limit") has no MS source: MS talks about CPU for low-priority tasks, not about connection bandwidth.
- The network effect can't be measured on a VM without a network; writing a value that MS doesn't honor or doesn't document would be a fake tweak.

## Sources
- https://learn.microsoft.com/en-us/windows/win32/procthread/multimedia-class-scheduler-service – MS, accessed 2026-10-18: `SystemResponsiveness` (REG_DWORD, rounded to multiples of 10, values below 10 and above 100 treated as 20, 100 turns off MMCSS); `NetworkThrottlingIndex` isn't listed.
- https://learn.microsoft.com/en-my/answers/questions/4324930/network-throttling-mechanism – community answer (this is NOT MS documentation), accessed 2026-10-18: 10 by default, `ffffffff` as off.

## Defaults on a fresh 26H2
Read from the Home and Pro VMs (build 26300.9457), 2026-10-18 (Home = Pro, read only), key `SystemProfile`:
- `NetworkThrottlingIndex`: **DWORD 10** (0x0000000A).
- `SystemResponsiveness`: **DWORD 20** (0x00000014).
- The key contains only these two values and the `Tasks` subkey.
- Not settled: the effect of writing 0xFFFFFFFF or its persistence after a restart (not tested), the network effect (VM without a network).

## Detection and undo
Not applicable, the item isn't in the program. If it were ever reconsidered: only `NetworkThrottlingIndex` = 0xFFFFFFFF in `registry[]` (`original` = 10 according to the VM reading), `risk=experimental`, without a `SystemResponsiveness` entry.

## Risks and warnings
Reasons in the "What it changes" section. If the item were ever added, it would have to say that the value comes from unofficial guides, that MS doesn't document it, and that the effect is unmeasured.

## VM test
Not applicable (the item isn't in the program). Only the reading of the defaults on the Home and Pro VMs was done on 2026-10-18 (10 and 20, see "Defaults on a fresh 26H2"). Writing 0xFFFFFFFF, persistence after a restart and the network effect weren't checked.
