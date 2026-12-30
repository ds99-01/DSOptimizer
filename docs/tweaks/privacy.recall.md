# privacy.recall – Recall: AllowRecallEnablement i DisableAIDataAnalysis (migawki)

## Werdykt 26H2
Nie ma w programie: nie dowiedziono (VM bez NPU, funkcja niedostępna). Dotyczy obu wartości: `AllowRecallEnablement` i `DisableAIDataAnalysis` (migawki). To nie jest dowód braku skutku na sprzęcie z NPU, tylko brak możliwości sprawdzenia na naszych VM.

## Co zmienia
Pozycji nie ma w katalogu, nic nie zmienia. Rozważane wpisy:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI`, `AllowRecallEnablement`, DWord, `0`.
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsAI` i `HKCU\Software\Policies\Microsoft\Windows\WindowsAI` (na VM `HKU\<SID>\...`), `DisableAIDataAnalysis`, DWord, `1` (wyłączenie zapisywania migawek).

Gdyby pozycja kiedyś weszła (po teście na sprzęcie z NPU): `suggested=false` i ostrzeżenie „usuwa zapisane migawki”.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457).

## Wartości domyślne na świeżym 26H2
Odczyt z VM, 2026-10-21: funkcja Windows `Recall` = `DisabledWithPayloadRemoved` (Home i Pro); wartości polityk `WindowsAI` brak.

## Detekcja i undo
Nie dotyczy (pozycja nie jest w katalogu).

## Ryzyka i ostrzeżenia
Nie dotyczy (pozycja nie jest w katalogu).

## Test VM
Nie dotyczy: pozycji nie ma w katalogu, więc nie ma dla niej automatycznego testu. Wynik prób na VM jest niżej.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: odczyt stanu funkcji `Recall` i stron w Ustawieniach, zapis obu polityk, restart VM. Wynik: **brak skutku do pokazania**. Funkcja `Recall` = `DisabledWithPayloadRemoved` przed zmianą i po restarcie, a w Ustawieniach nie ma strony Recall (VM bez NPU). To samo dotyczy migawek (`DisableAIDataAnalysis`), bo funkcja jest niedostępna.
