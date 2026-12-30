# privacy.spotlight-settings – Spotlight w Ustawieniach (DisableWindowsSpotlightOnSettings)

## Werdykt 26H2
Nie ma w programie: brak skutku do pokazania.

## Co zmienia
Pozycji nie ma w katalogu, nic nie zmienia. Rozważany wpis: `HKCU\Software\Policies\Microsoft\Windows\CloudContent`, `DisableWindowsSpotlightOnSettings`, DWord, `1`.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM, 2026-10-21: wartość `DisableWindowsSpotlightOnSettings` brak (Home i Pro).

## Detekcja i undo
Nie dotyczy (pozycja nie jest w katalogu).

## Ryzyka i ostrzeżenia
Nie dotyczy (pozycja nie jest w katalogu).

## Test VM
Nie dotyczy: pozycji nie ma w katalogu, więc nie ma dla niej automatycznego testu. Wynik prób na VM jest niżej.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: zapis polityki, przegląd Ustawień, restart VM. Wynik: **brak skutku**, także po restarcie VM.
