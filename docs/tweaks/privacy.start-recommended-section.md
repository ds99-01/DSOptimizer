# privacy.start-recommended-section – Ukryj całą sekcję „Proponowane” („Ostatnie”) w menu Start

## Werdykt 26H2
Portować: polityka `HideRecommendedSection` chowa sekcję „Proponowane” w Start (w nowszym menu Start nazywa się „Ostatnie”); testy na VM 26H2 (Home i Pro, dwa buildy) pokazały realny skutek. Pozycja niesugerowana: sekcja pokazuje także ostatnio otwierane pliki, z których można korzystać na co dzień.

## Co zmienia
- `HKCU\Software\Policies\Microsoft\Windows\Explorer` (w silniku `HKU\<SID zalogowanego>`), wartość `HideRecommendedSection`, **DWord**, ustawiana na `1`; `scope=user`.
- Sekcja znika z menu Start po restarcie Eksploratora (`tools.restart-explorer`) albo po ponownym zalogowaniu, a także po restarcie komputera; zaraz po zapisie jeszcze jest. Po cofnięciu wraca. Apply nie restartuje niczego; w katalogu pozycja ma `effectAfter` = `explorerRestart`, więc program mówi o tym po zmianie.
- Pomiary są z buildów 26300.9457 i 26300.10251; nie sprawdzono na 25H2 (26200).
- Ta sama wartość w `HKLM\SOFTWARE\Policies\Microsoft\Windows\Explorer` daje ten sam skutek (opisane, bez własnej pozycji); pozycja używa zakresu użytkownika.
- `HideRecommendedPersonalizedSites` zawiera się w tej pozycji (patrz `privacy.recommended-personalized-sites.md`).

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Test na VM 26H2 Pro i Home, 2026-12-27/28 (build 26300.10251, a Home także 26300.9457; konto lokalne): menu Start zaraz po zapisie, po restarcie Eksploratora i po ponownym zalogowaniu (sekcja „Obserwacja skutku”).
- Opisane przez Microsoft w Policy CSP (Pro i wyższe, bez Home); dla Home dowodem jest test na VM.

## Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: wartość `HideRecommendedSection` **brak** i **brak klucza** `...\Policies\Microsoft\Windows\Explorer` (klucz nadrzędny `...\Policies\Microsoft\Windows` istnieje).

## Detekcja i undo
- Detekcja: `HideRecommendedSection` = DWORD 1 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala: wartość i klucz `Explorer`, których nie było przed apply, po undo znów nie istnieją; `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżenia w katalogu: „Razem z sekcją znikają z menu Start ostatnio otwierane pliki.” oraz „Zmiana zadziała po ponownym uruchomieniu Eksploratora albo po ponownym zalogowaniu. W niektórych wersjach Windows 11 sekcja może zostać.”
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): Ustawienia po zmianie dalej pokazują włączony i aktywny przełącznik „Ostatnie”, bez informacji o zasadach (build 26300.10251). Nie sprawdzono na 25H2 ani z kontem Microsoft.

## Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-start-recommended-section`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `privacy-start-recommended-section` (`Flow=Full`) w `tests/vm/cases.psd1` (`KeyAbsentAfterUndo` dla klucza `Policies\...\Explorer` użytkownika, `NotWrittenTo` dla `HKCU` procesu Administratora). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Klucz `Policies\Microsoft\Windows\Explorer` użytkownika utworzony przez apply po undo nie istnieje (`KeyAbsentAfterUndo`), HKCU Administratora bez zmian. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

## Obserwacja skutku
- **Pro** (`DSO-EN-Pro`), 2026-12-27/28, build 26300.10251, nowsze menu Start (sekcja „Recent”). Metoda: sekcja wypełniona nowymi skrótami i otwartymi plikami, zrzut menu Start przy każdym stanie. Wynik: zaraz po zapisie sekcja jeszcze jest, po restarcie Eksploratora znika, po ponownym zalogowaniu dalej jej nie ma.
- **Home** (`DSO-PL-Home`), 2026-12-27/28, build 26300.10251, nowsze menu Start (sekcja „Ostatnie”). Ta sama metoda. Wynik: zaraz po zapisie sekcja jeszcze jest, po restarcie Eksploratora znika, a po samym ponownym zalogowaniu też znika.
- **Home** (`DSO-PL-Home`), 2026-12-27/28, build 26300.9457 (sekcja „Proponowane”): znika po restarcie Eksploratora.
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: sekcja znika po restarcie Eksploratora, a po cofnięciu i kolejnym restarcie wraca.

Wcześniejsze obserwacje:
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zrzut menu Start przed i po zapisie polityki oraz restarcie Eksploratora, a także po restarcie VM. Wynik: sekcja „Proponowane” znika z Start (po restarcie Eksploratora i po restarcie VM); po cofnięciu wraca.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.
