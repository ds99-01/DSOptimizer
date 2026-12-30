<!-- source: docs/tweaks/privacy.notepad-ai.md sha256: 961be15e00820477c9b0a3e8117b869a84a728fc6c653ffa51000f2e55aebe63 -->

# privacy.notepad-ai – Turn off AI features in Notepad

## Verdict for 26H2
In the program as a setting, risk: caution. It is not one of the suggested items. One value described by Microsoft; a test on a 26H2 VM (Home and Pro) showed that the "Writing tools" / "Narzędzia do pisania" button (AI features) disappears from Notepad, and that after the change Notepad starts and works. `risk=caution`, because a Notepad feature disappears.

## What it changes
- `HKLM\SOFTWARE\Policies\WindowsNotepad`, **DWord** value `DisableAIFeatures` set to `1`; `scope=machine`.
- On a fresh 26H2 there's no `WindowsNotepad` key (the `HKLM\SOFTWARE\Policies` key exists). Apply creates the key, undo deletes the value and the key, if the change created it and it's empty.
- No Windows restart. In the test Notepad was started again in every phase; whether an already open Notepad window shows the change right away wasn't checked.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account, with network): write through the registry API (.NET) and observation of the Notepad window (UI Automation, screenshots).
- Microsoft Learn, "Manage AI features in Notepad": https://learn.microsoft.com/en-us/windows/client-management/manage-notepad (ms.date 2025-04-30, accessed 2026-11-07): "To disable AI features in Notepad, set the `DisableAIFeatures` registry value to `1` under `HKLM:\SOFTWARE\Policies\WindowsNotepad`."; requirements: "Windows 11, version 22H2 or later.", "Notepad version 11.2503.16.0 or later.". The page doesn't give the data type; **DWord** following Win11Debloat and WinUtil.
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), file `Regfiles/Disable_Notepad_AI_Features.reg`, lines 2–3; accessed 2026-11-06.
- WinUtil: https://github.com/ChrisTitusTech/winutil (branch main), file `config/tweaks.json`, lines 953–975; accessed 2026-11-06.

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `HKLM\SOFTWARE\Policies` key exists, the `HKLM\SOFTWARE\Policies\WindowsNotepad` key and the `DisableAIFeatures` value: **none** (the "Writing tools" button in Notepad).

## Detection and undo
- Detection: `DisableAIFeatures` = `1` -> `Applied`; missing value or a different value -> `NotApplied`.
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it; a value that was already there comes back) and deletes the `WindowsNotepad` key if apply created it and it's empty. `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- The `HKLM\SOFTWARE\Policies` key existed before apply and stays.

## Risks and warnings
- `risk=caution`, `suggested=false`: the "Writing tools" / "Narzędzia do pisania" button (AI tools) disappears from Notepad.
- Warning in the catalog: "Notepad's AI features (the "Writing tools" button) won't be available until you undo this item."
- According to Microsoft the value works in Notepad from version 11.2503.16.0; the test used Notepad 11.2605.34.0.

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on Home (English Windows) and Pro (English and Polish Windows). The test detected the state before the change (`NotApplied`), applied the item (`Applied`), undid it and detected `NotApplied` again. This tests the write and undo; the effect is described in "Observed effect".

## Observed effect
Notepad (11.2605.34.0) started again in every phase and closed after reading (UI Automation, screenshots), before the write, after the write and after undo.
- **Home** (English Windows), 2026-11-07. Result: before the write the "Writing tools" button is there; after the write it isn't; after undo it is. Notepad started and was running after 10 s in every phase.
- **Pro** (English Windows), 2026-11-07. Same result as on Home; after the change Notepad starts and is running after 10 s.
- Wording: the "Writing tools" / "Narzędzia do pisania" button (read in English and in Polish).
- Not checked: the Notepad AI features themselves beyond the presence of the button, Notepad versions other than 11.2605.34.0.
