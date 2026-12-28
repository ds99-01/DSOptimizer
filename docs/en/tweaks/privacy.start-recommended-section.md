<!-- source: docs/tweaks/privacy.start-recommended-section.md sha256: cd14b007a287fd1a6941be2d8e9bc9f7e82e30ceaf37904a4341bafb0b3d23c5 -->

# privacy.start-recommended-section – Hide the whole "Recommended" ("Recent") section in Start

## Verdict for 26H2
Port: the `HideRecommendedSection` policy hides the "Recommended" section in Start (called "Recent" in the newer Start menu); tests on 26H2 VMs (Home and Pro, two builds) showed a real effect. Non-suggested item: the section also shows recently opened files, which can be useful every day.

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
Reading from the DSO-26H2-Home and DSO-26H2-Pro VMs, 2026-10-21: value `HideRecommendedSection` **none** and the `...\Policies\Microsoft\Windows\Explorer` **key missing** (the parent key `...\Policies\Microsoft\Windows` exists).

## Detection and undo
- Detection: `HideRecommendedSection` = DWORD 1 -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal: the value and the `Explorer` key, which didn't exist before apply, again don't exist after undo; `original` = `<RemoveEntry>` is only a fallback.

## Risks and warnings
- `risk=safe`, `suggested=false`.
- Warnings in the catalog: "Recently opened files disappear from the Start menu together with the section." and "The change works after File Explorer restarts or after you sign in again. In some Windows 11 versions the section may stay."
- Beyond the notes in the program (in the technical details or only here): after the change Settings still shows the "Recent" toggle on and active, with no information about a policy (build 26300.10251). Not checked on 25H2 or with a Microsoft account.

## VM test
VM run of 2026-11-05 (build 26300.9457) on Windows 11 26H2 in English and Polish: `DSO-EN-Home` and `DSO-PL-Home` (Core), `DSO-EN-Pro` and `DSO-PL-Pro` (Professional), **Passed** on each: case `privacy-start-recommended-section`. Full run on each VM: 861 passed, 0 failed, 25 skipped. Earlier runs on Polish Windows below.

Case `privacy-start-recommended-section` (`Flow=Full`) in `tests/vm/cases.psd1` (`KeyAbsentAfterUndo` for the user's `Policies\...\Explorer` key, `NotWrittenTo` for the `HKCU` of the Administrator process). VM run on 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home and DSO-26H2-Pro – passed**, steps detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, state after apply confirmed by an independent reading, final state = state before (`SnapshotDiff` empty). The user's `Policies\Microsoft\Windows\Explorer` key created by apply doesn't exist after undo (`KeyAbsentAfterUndo`), the Administrator's HKCU unchanged. A separate VM measurement of 2026-10-21 passed on Home and Pro.

## Observed effect
- **Pro** (`DSO-EN-Pro`), 2026-12-27/28, build 26300.10251, newer Start menu (section "Recent"). Method: the section filled with new shortcuts and opened files, a screenshot of the Start menu in each state. Result: right after the write the section is still there, after restarting File Explorer it disappears, after signing in again it's still gone.
- **Home** (`DSO-PL-Home`), 2026-12-27/28, build 26300.10251, newer Start menu (section "Ostatnie", Recent). Same method. Result: right after the write the section is still there, after restarting File Explorer it disappears, and after only signing in again it disappears too.
- **Home** (`DSO-PL-Home`), 2026-12-27/28, build 26300.9457 (section "Proponowane", Recommended): it disappears after restarting File Explorer.
- **Pro** (`DSO-EN-Pro`) and **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, change and undo made with version 4.0.9: the section disappears after restarting File Explorer, and after undo and another restart it comes back.

Earlier observations:
- **Home** (`DSO-26H2-Home`), 2026-10-21. Method: screenshot of the Start menu before and after writing the policy and restarting File Explorer, and also after restarting the VM. Result: the "Proponowane" (Recommended) section disappears from Start (after restarting File Explorer and after restarting the VM); after undo it comes back.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Same method and same result.
