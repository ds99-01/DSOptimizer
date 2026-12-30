# privacy.start-recommended-section – Ukryj całą sekcję „Proponowane” („Ostatnie”) w menu Start

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Polityka `HideRecommendedSection` chowa sekcję „Proponowane” w Start (w nowszym menu Start nazywa się „Ostatnie”); testy na VM 26H2 (Home i Pro, dwa buildy) pokazały realny skutek. Pozycja niesugerowana: sekcja pokazuje także ostatnio otwierane pliki, z których można korzystać na co dzień.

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
Odczyt z VM Home i Pro, 2026-10-21: wartość `HideRecommendedSection` **brak** i **brak klucza** `...\Policies\Microsoft\Windows\Explorer` (klucz nadrzędny `...\Policies\Microsoft\Windows` istnieje).

## Detekcja i undo
- Detekcja: `HideRecommendedSection` = DWORD 1 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala: wartość i klucz `Explorer`, których nie było przed apply, po undo znów nie istnieją; `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżenia w katalogu: „Razem z sekcją znikają z menu Start ostatnio otwierane pliki.” oraz „Zmiana zadziała po ponownym uruchomieniu Eksploratora albo po ponownym zalogowaniu. W niektórych wersjach Windows 11 sekcja może zostać.”
- Ustawienia po zmianie dalej pokazują włączony i aktywny przełącznik „Ostatnie”, bez informacji o zasadach (build 26300.10251). Nie sprawdzono na 25H2 ani z kontem Microsoft.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Klucz `Policies\Microsoft\Windows\Explorer` użytkownika utworzony przy zastosowaniu po cofnięciu nie istnieje, HKCU Administratora bez zmian.

## Obserwacja skutku
- **Pro** (angielski Windows, sekcja „Recent”) i **Home** (polski Windows, sekcja „Ostatnie”), 2026-12-27/28, build 26300.10251, nowsze menu Start. Metoda: sekcja wypełniona nowymi skrótami i otwartymi plikami, zrzut menu Start przy każdym stanie. Wynik: zaraz po zapisie sekcja jeszcze jest, po restarcie Eksploratora znika. Na Pro po ponownym zalogowaniu dalej jej nie ma, a na Home znika też po samym ponownym zalogowaniu.
- **Pro** (angielski Windows) i **Home** (polski Windows), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: sekcja znika po restarcie Eksploratora, a po cofnięciu i kolejnym restarcie wraca.
- **Home** (polski Windows), 2026-12-27/28, build 26300.9457 (sekcja „Proponowane”): znika po restarcie Eksploratora.
- **Home** i **Pro** (ten sam wynik), polski Windows, 2026-10-21. Metoda: zrzut menu Start przed zapisem polityki, po zapisie i restarcie Eksploratora oraz po restarcie VM. Wynik: sekcja „Proponowane” znika ze Start po restarcie Eksploratora i po restarcie VM; po cofnięciu wraca.
