# privacy.search-highlights – wyróżnienia wyszukiwania (EnableDynamicContentInWSB)

## Werdykt 26H2
Nie ma w programie: brak skutku do pokazania. Strona główna wyszukiwania (Win+S) nie ma wyróżnień już przed zmianą, a w Ustawieniach nie ma przełącznika.

## Co zmienia
Pozycji nie ma w katalogu, nic nie zmienia. Rozważany wpis: `HKLM\SOFTWARE\Policies\Microsoft\Windows\Windows Search`, `EnableDynamicContentInWSB`, DWord, `0`.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457).

## Wartości domyślne na świeżym 26H2
Odczyt z VM, 2026-10-21: wartość `EnableDynamicContentInWSB` brak (Home i Pro).

## Detekcja i undo
Nie dotyczy (pozycja nie jest w katalogu).

## Ryzyka i ostrzeżenia
Nie dotyczy (pozycja nie jest w katalogu).

## Test VM
Nie dotyczy: pozycji nie ma w katalogu, więc nie ma dla niej automatycznego testu. Wynik prób na VM jest niżej.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), 2026-10-21. Metoda: zrzut strony głównej wyszukiwania (Win+S) i przegląd Ustawień przed zapisem polityki oraz po zapisie i restarcie Eksploratora. Wynik: **brak skutku do pokazania**. Wyróżnień nie ma ani przed, ani po, a w Ustawieniach nie ma przełącznika.
