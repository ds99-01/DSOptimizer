<!-- source: docs/tweaks/privacy.online-speech.md sha256: de587781995f60ba39440a5e9cb0e05a95cb52e89839a41501140e0d9ba9df50 -->

# privacy.online-speech – Turn off online speech recognition

## Verdict for 26H2
In the program as a setting, risk: caution. It is not one of the suggested items. The evidence is reversed: on a clean 26H2 VM (Home and Pro) the online speech recognition toggle is already off, so writing `0` changes nothing on screen; a test with the opposite value showed that `HasAccepted` controls the toggle both ways (`1` = on, `0` = off). The item makes sense when the user turned online speech recognition on earlier. Evidence: toggle state in Settings; the content itself wasn't observed.

## What it changes
- `HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy` (in the engine `HKU\<SID of the signed-in user>`), value `HasAccepted`, **DWord**, set to `0`; `scope=user`.
- Mechanism of the toggle from a registry diff on the VM: switching it from off to on creates the `Settings` and `OnlineSpeechPrivacy` keys and writes `HasAccepted` = 1; switching it from on to off writes `HasAccepted` = 0.
- On a clean VM there are no `Speech_OneCore\Settings` and `Settings\OnlineSpeechPrivacy` keys (the `Speech_OneCore` key exists). Apply creates both keys; undo deletes the value and the `Settings` key together with `OnlineSpeechPrivacy` if apply created them.
- No restart: the toggle state shows in a newly opened Settings window.

## Sources
- Test on 26H2 Home and Pro VMs, 2026-11-07 (build 26300.9457, Windows not activated, local account, no network): write through the registry API (.NET), a registry diff after switching the toggle both ways, a write of the opposite value (`HasAccepted` = 1) and observation in Settings (UI Automation, screenshots).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (branch master), file `Regfiles/Disable_Telemetry.reg`, lines 8–10; accessed 2026-11-06.
- WinUtil: https://github.com/ChrisTitusTech/winutil (branch main), file `config/tweaks.json`, entry `OnlineSpeechPrivacy` (around lines 480–490, approximate line number); accessed 2026-11-06.
- No Microsoft documentation for this value; evidence: VM test (observation below).

## Defaults on a fresh 26H2
Reading from Home and Pro VMs (English Windows), 2026-11-07: the `HKCU\Software\Microsoft\Speech_OneCore` key exists, the `Speech_OneCore\Settings` and `Settings\OnlineSpeechPrivacy` keys and the `HasAccepted` value: **none** (the online speech recognition toggle off).

## Detection and undo
- Detection: `HasAccepted` = DWORD 0 -> `Applied`; missing value or a different value (including 1 written by the toggle) -> `NotApplied`.
- On a fresh Windows the toggle is off, but the value and the keys don't exist, so detection returns `NotApplied` (the program shows the item as not applied), and applying it writes `0`, creates both keys and changes nothing on screen. `Applied` also shows when the user turned the toggle off after turning it on earlier (Windows then writes `HasAccepted` = 0).
- Undo restores the snapshot from before the change from the journal (a missing value = deleting it, 1 = toggle on) and deletes the `Settings` key with `OnlineSpeechPrivacy` if apply created them; `original` from the catalog (`<RemoveEntry>`) is only a fallback.
- The `Speech_OneCore` key existed before apply and stays.

## Risks and warnings
- `risk=caution`, `suggested=false`: turns off online speech recognition; Windows says next to the toggle that apps with this technology can't be used then.
- Warning in the catalog: "According to Windows, you then can't use apps that rely on Microsoft's online speech recognition." Note in the catalog: "On a new Windows installation the online speech recognition toggle is usually already off."
- The warning is based on the Windows description next to the toggle: in English "If you turn off online speech recognition, you won’t be able to use apps that use Microsoft’s online speech recognition technology. …", in Polish "Jeśli wyłączysz rozpoznawanie mowy online, nie będzie można korzystać z aplikacji używających technologii rozpoznawania mowy online firmy Microsoft. …".
- Dictation (Win+H): not checked whether it stops working. The program's technical description says this wasn't checked.

## VM test
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** on Home (English Windows) and Pro (English and Polish Windows). The test detected the state before the change (`NotApplied`), applied the item (`Applied`), undid it and detected `NotApplied` again. This tests the write and undo; the effect is described in "Observed effect".

## Observed effect
The `ms-settings:privacy-speech` page in a newly opened Settings window (UI Automation, screenshots). The English heading: "Online speech recognition" (the Polish heading wasn't read as a separate element), the page description: "Use your voice for apps using Microsoft’s online speech recognition technology." ("Używaj głosu w aplikacjach, korzystając z technologii rozpoznawania mowy online firmy Microsoft." in Polish Windows).
- **Home** (English Windows), 2026-11-07. Method: writing `0`, with a reading before the write, after the write and after undo; then the reverse evidence: a write of `HasAccepted` = 1 (with side values from the same registry diff, undone afterwards) and a return to `HasAccepted` = 0. Result: when writing `0` the toggle was off in all phases, because it was already off on the clean VM; in the reverse evidence writing `1` turns the toggle on and shows the "Start contributing my voice clips" section, and returning to `0` turns it off again. Evidence: toggle state in Settings; the content itself wasn't observed.
- **Pro** (English Windows), 2026-11-07. Same method and same result.
- Not checked: whether dictation (Win+H) stops working, or the apps that use online speech recognition themselves.
