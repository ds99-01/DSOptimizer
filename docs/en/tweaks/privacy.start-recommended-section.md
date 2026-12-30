<!-- source: docs/tweaks/privacy.start-recommended-section.md sha256: 7b6c9be55b66d44e6350e9bd42dd845f676804a652c52b486fec91c8adec0217 -->

# privacy.start-recommended-section – Hide the whole "Recommended" ("Recent") section in Start

## Verdict for 26H2
In the program as a setting, risk: safe. The `HideRecommendedSection` policy hides the "Recommended" section in Start (called "Recent" in the newer Start menu); tests on 26H2 VMs (Home and Pro, two builds) showed a real effect. Non-suggested item: the section also shows recently opened files, which can be useful every day.

## What it changes
- `HKCU\Software\Policies\Microsoft\Windows\Explorer` (in the engine `HKU\<SID of the signed-in user>`), value `HideRecommendedSection`, **DWord**, set to `1`; `scope=user`.
- The section disappears from the Start menu after File Explorer restarts (`tools.restart-explorer`) or after you sign in again, and also after a computer restart; right after the write it's still there. After undo it comes back. Apply doesn't restart anything; in the catalog the item has `effectAfter` = `explorerRestart`, so the program says this after the change.
- The measurements come from builds 26300.9457 and 26300.10251; not checked on 25H2 (26200).
- The same value in `HKLM\SOFTWARE\Policies\Microsoft\Windows\Explorer` gives the same effect (described, without its own item); the item uses the user scope.
- `HideRecommendedPersonalizedSites` is included in this item (see `privacy.recommended-personalized-sites.md`).

## Sources
- Test on 26H2 Home and Pro VMs, 2026-10-21 (build 26300.9457, Windows not activated, local account): write through the registry API (.NET `RegistryKey`) and observation in Settings (UI Automation, screenshots).
- Test on 26H2 Pro and Home VMs, 2026-12-27/28 (build 26300.10251, Home also 26300.9457; local account): the Start menu right after the write, after restarting File Explorer and after signing in again (section "Observed effect").
- Documented by Microsoft in Policy CSP (Pro and higher, Home isn't listed); on Home the evidence is the VM test.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs, 2026-10-21: value `HideRecommendedSection` **none** and the `...\Policies\Microsoft\Windows\Explorer` **key missing** (the parent key `...\Policies\Microsoft\Windows` exists).

## Detection and undo
- Detection: `HideRecommendedSection` = DWORD 1 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal: the value and the `Explorer` key, which didn't exist before apply, again don't exist after undo; `original` = `<RemoveEntry>` is only a fallback.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- Warnings in the catalog: "Recently opened files disappear from the Start menu together with the section." and "The change works after File Explorer restarts or after you sign in again. In some Windows 11 versions the section may stay."
- After the change Settings still shows the "Recent" toggle on and active, with no information about a policy (build 26300.10251). Not checked on 25H2 or with a Microsoft account.

## VM test
Windows 11 26H2 (build 26300.9457), Home and Pro: 2026-10-21 (Polish Windows) and 2026-11-05 (Polish and English Windows): **Passed** on each version.
- Details from 2026-10-21, Home and Pro: before the change `NotApplied`, after apply `Applied`, after undo `NotApplied`. An independent reading confirmed the state after apply, and after undo the state was the same as before the change. The user's `Policies\Microsoft\Windows\Explorer` key created by apply doesn't exist after undo, the Administrator's HKCU unchanged.

## Observed effect
- **Pro** (English Windows, section "Recent") and **Home** (Polish Windows, section "Ostatnie", Recent), 2026-12-27/28, build 26300.10251, newer Start menu. Method: the section filled with new shortcuts and opened files, a screenshot of the Start menu in each state. Result: right after the write the section is still there, after restarting File Explorer it disappears. On Pro it's still gone after signing in again, and on Home it also disappears after only signing in again.
- **Pro** (English Windows) and **Home** (Polish Windows), 2026-12-28, build 26300.10251, change and undo made with version 4.0.9: the section disappears after restarting File Explorer, and after undo and another restart it comes back.
- **Home** (Polish Windows), 2026-12-27/28, build 26300.9457 (section "Proponowane", Recommended): it disappears after restarting File Explorer.
- **Home** and **Pro** (same result), Polish Windows, 2026-10-21. Method: a screenshot of the Start menu before writing the policy, after writing it and restarting File Explorer, and after restarting the VM. Result: the "Proponowane" (Recommended) section disappears from Start after restarting File Explorer and after restarting the VM; after undo it comes back.
