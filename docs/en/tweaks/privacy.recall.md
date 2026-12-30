<!-- source: docs/tweaks/privacy.recall.md sha256: a7a3bfcff98ca40bb6abf1e0276968ca1341f97c9ac7a1419701f6f3b9b4c2cb -->

# privacy.recall – Recall: AllowRecallEnablement and DisableAIDataAnalysis (snapshots)

## Verdict for 26H2
Not in the program: not proven (VM without an NPU, feature unavailable). This applies to both values: `AllowRecallEnablement` and `DisableAIDataAnalysis` (snapshots). This isn't evidence that there is no effect on hardware with an NPU, only that it couldn't be checked on our VMs.

## What it changes
The item isn't in the catalog and changes nothing. Entries considered:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI`, `AllowRecallEnablement`, DWord, `0`.
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI` and `HKCU\Software\Policies\Microsoft\Windows\WindowsAI` (on the VM `HKU\<SID>\...`), `DisableAIDataAnalysis`, DWord, `1` (turns off saving snapshots).

If the item ever goes in (after a test on hardware with an NPU): `suggested=false` and the warning "deletes saved snapshots".

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: Windows feature `Recall` = `DisabledWithPayloadRemoved` (Home and Pro); `WindowsAI` policy values: none.

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable (the item isn't in the catalog).

## VM test
Not applicable: the item isn't in the catalog, so there is no automated test for it. The result of the VM trials is below.

## Observed effect
- **Home** and **Pro** (same result), 2026-10-21. Method: reading the state of the `Recall` feature and the Settings pages, writing both policies, restarting the VM. Result: **no effect to show**. The `Recall` feature = `DisabledWithPayloadRemoved` before the change and after the restart, and Settings has no Recall page (VM without an NPU). The same applies to snapshots (`DisableAIDataAnalysis`), because the feature is unavailable.
