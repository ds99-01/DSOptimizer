<!-- source: docs/tweaks/privacy.copilot-policy.md sha256: 5cb65725d6ca21753d520fdf55f4f185373a25e5a27c72abb908b9c3737a425d -->

# privacy.copilot-policy – TurnOffWindowsCopilot policy

## Verdict for 26H2
Not in the program: the `TurnOffWindowsCopilot` policy has no effect on 26H2 (no evidence). Removing the `Microsoft.Copilot` app is a separate matter (the Apps category), not this item.

## What it changes
The item isn't in the catalog and changes nothing. Entry considered: `HKCU\Software\Policies\Microsoft\Windows\WindowsCopilot`, value `TurnOffWindowsCopilot`, DWord, `1` (`scope=user`; on the VM `HKU\<SID>\...`).

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457).

## Defaults on a fresh 26H2
Reading from the VMs, 2026-10-21: all `Software\Policies\...` values: none (Home and Pro). The `Microsoft.Copilot` app: on Home installed and pinned, on Pro not present.

## Detection and undo
Not applicable (the item isn't in the catalog).

## Risks and warnings
Not applicable. The item didn't make it into the catalog. It can come back if a VM test shows an effect.

## VM test
Not applicable: the item isn't in the catalog, so there is no VM case.

## Observed effect
- **Home** (Polish Windows), 2026-10-21. Method: writing the policy through the registry API, restarting File Explorer, the Win+C key and the taskbar button. Result: **no effect**, the Copilot app (preinstalled and pinned) still opens with Win+C, and the button stays.
- **Pro** (Polish Windows), 2026-10-21. Result: **no effect to show**, because a fresh Pro has no Copilot app (there is nothing to turn off).
