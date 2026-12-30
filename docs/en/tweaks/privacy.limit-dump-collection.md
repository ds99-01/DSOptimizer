<!-- source: docs/tweaks/privacy.limit-dump-collection.md sha256: 4cc6a323e16b96b9a166df4826f50cd35102492f34ce50df4a8cd782d591cbd5 -->

# privacy.limit-dump-collection – LimitDumpCollection

## Verdict for 26H2
Not in the program: no effect to show.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection`, `LimitDumpCollection`, DWord, `1` (Microsoft policy: Windows Error Reporting sends only kernel mini dumps and user mode "triage" dumps; applies only to the optional diagnostic data path).

## Sources
- Microsoft documentation: the `System/LimitDumpCollection` policy (Windows 11). The registry value name in the `DataCollection` key was a hypothesis to be checked on the VM.
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: value `LimitDumpCollection`: none (Home and Pro).

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable. The item didn't make it into the catalog.

## VM test
Not applicable: the item isn't in the catalog, so there is no VM case.

## Observed effect
- **Home** (Polish Windows), 2026-10-21. Method: writing the policy and checking the Diagnostics & feedback page in Settings. Result: **no effect**.
- **Pro** (Polish Windows), 2026-10-21. Same method and same result.
