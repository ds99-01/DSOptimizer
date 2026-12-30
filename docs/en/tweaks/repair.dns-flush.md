<!-- source: docs/tweaks/repair.dns-flush.md sha256: 00e2f57ea2c6e95d9a63a05d459535804534b61a32abdc9ea369758826d6329f -->

# repair.dns-flush – Clear the DNS cache

## Verdict for 26H2
In the program as an action, risk: safe ("Repairs" category). Clearing the name resolution cache (`Clear-DnsClientCache`) works on 26H2 Home and Pro, and the effect can be confirmed by verification (`Get-DnsClientCache`). No undo: the cache rebuilds itself.

## What it changes
Clears the DNS client cache (the `Dnscache` service). Doesn't change DNS settings, the `hosts` file, the registry or the adapter configuration. Script:
1. `Get-DnsClientCache` – reading before (the number of entries for the message).
2. `Clear-DnsClientCache`.
3. `Get-DnsClientCache` – verification, compared with the file `%SystemRoot%\System32\drivers\etc\hosts` (read-only).

Success criterion: every entry that stays in the cache after clearing is for a name from the `hosts` file or for its reverse name (`*.in-addr.arpa`, `*.ip6.arpa`), of any type and status. An empty cache is also a success. Any other entry = `Failed` "The DNS cache wasn't cleared: N entries remain." Success: "Cleared the DNS cache (entries before: N, after: M – only entries from the hosts file)."

A drop in the number of entries isn't evidence: `Get-DnsClientCache` doesn't show public names resolved by `Resolve-DnsName` or by apps (measurement on Pro with a network), so "before" is sometimes smaller than it seems.

## Sources
- Test on 26H2 Home and Pro VMs (build 26300.9457), 2026-10-22: `ipconfig /flushdns` (code 0) and `Clear-DnsClientCache` give the same cache state.
- The MS documentation (the cmdlet pages for `Clear-DnsClientCache` and `Get-DnsClientCache`) was not checked; the evidence is the VM test. The behavior "entries from `hosts` stay" comes only from the measurement.

## Defaults on a fresh 26H2
DNS cache after clearing on a VM where the test had added an entry to `hosts` (this isn't the state of Windows itself): Home 2 entries (A for the name from `hosts` and PTR `67.45.123.10.in-addr.arpa`, TTL about 604,700 s), Pro the same (reading 2026-10-22). With a network (Pro): 3 entries, all from `hosts` (A, PTR and a negative AAAA with status 9501); `wpad` and the negative name disappear.

## Detection and undo
Not applicable: `kind=action` has no detection or undo. The evidence of the effect is the verification in the script: code 0 without it isn't enough. The cache rebuilds itself with the next queries.

## Risks and warnings
- `risk=safe`: the operation doesn't change any settings, and the cache rebuilds itself.
- Entries from `hosts` stay in the cache after clearing (normal Windows behavior), and the program counts them as cleared.
- Opening websites for the first time after clearing may be a little slower.
- The action doesn't repair the network and doesn't change the DNS servers.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-22 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-22, Home and Pro, no network: the test added a test entry to `hosts`, the program reported "Cleared the DNS cache (entries before: 2, after: 2 – only entries from the hosts file)", and an independent `Get-DnsClientCache` read confirmed it.
- **Not checked:** whether this item removes an entry from outside `hosts` from the cache. Without a network, regular DNS answers don't get into the cache, so the test doesn't show this; it remains to be observed on hardware.

## Observed effect
Method: reading `Get-DnsClientCache` before and after `Clear-DnsClientCache` (and `ipconfig /flushdns`), after resolving names (`Resolve-DnsName`) with the network connected.
- **Home** (build 26300.9457, no network), 2026-10-22: after clearing (both methods) only 2 entries from `hosts` stay (A for the name and PTR). Effect: the cache is cleared except for the entries from `hosts`.
- **Pro** (build 26300.9457), 2026-10-22: without a network the same as Home; with a network 3 entries, all from `hosts`, while `wpad` and the negative entry disappear. Public names resolved by `Resolve-DnsName` weren't visible in `Get-DnsClientCache` either before or after clearing, so the criterion isn't based on the drop in the number of entries.
