# privacy.search-connected-web – polityka ConnectedSearchUseWeb

## Werdykt 26H2
Nie ma w programie: brak skutku na 26H2. Po ustawieniu `ConnectedSearchUseWeb` = 0 Bing dalej jest w wynikach wyszukiwania. Działające mechanizmy opisuje `privacy.search-web-results.md`.

## Co zmienia
Pozycji nie ma w katalogu, nic nie zmienia. Rozważany wpis: `HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search`, `ConnectedSearchUseWeb`, DWord, `0`.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457).

## Wartości domyślne na świeżym 26H2
Odczyt z VM, 2026-10-21: wartość `ConnectedSearchUseWeb` brak (Home i Pro).

## Detekcja i undo
Nie dotyczy (pozycja nie jest w katalogu).

## Ryzyka i ostrzeżenia
Nie dotyczy (pozycja nie jest w katalogu).

## Test VM
Nie dotyczy: pozycji nie ma w katalogu, więc nie ma dla niej automatycznego testu. Wynik prób na VM jest niżej.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: zapis polityki, restart Eksploratora i SearchHost, wyniki wyszukiwania dla frazy „pogoda”. Wynik: **brak skutku**, Bing dalej w wynikach.
