# privacy.start-recommendations – Wyłącz porady i propozycje aplikacji w menu Start

## Werdykt 26H2
Portować: przełącznik zaleceń w Start zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano (w menu Start nie było treści tego typu, więc zmiany w menu nie widać).

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (w silniku `HKU\<SID zalogowanego>`), wartość `Start_IrisRecommendations`, **DWord**, ustawiana na `0`; `scope=user`.
- Ustawienia pokazują nowy stan od razu; widok menu Start (według obserwacji na VM po restarcie Eksploratora i zabiciu SearchHost oraz StartMenuExperienceHost) katalog opisuje jako widoczny po ponownym zalogowaniu. Apply nie restartuje niczego; czy sam `tools.restart-explorer` wystarcza, nie sprawdzano (ostrzeżenie: „sam restart Eksploratora może nie wystarczyć”).
- Pozycja nie chowa sekcji „Proponowane” („Ostatnie”) z ostatnimi plikami: robi to `privacy.start-recommended-section`.
- Uwaga do testów UI: na Home po pierwszym restarcie z siecią włączyła się nowa wersja menu Start (w Ustawieniach `AutomationId` pola to `SystemSettings_Start_IrisRecommendations_CheckBox` zamiast `_ToggleSwitch`); wartość rejestru się nie zmienia.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Test na VM 26H2 Pro, 2026-12-27/28 (build 26300.10251, konto lokalne): menu Start i przełącznik w Ustawieniach po zapisie.
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `Explorer\Advanced` istnieje, `Start_IrisRecommendations` **brak** (przełącznik włączony).

## Detekcja i undo
- Detekcja: wszystkie wartości z sekcji „Co zmienia” równe zapisanym -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu to tylko fallback.
- Klucz `Explorer\Advanced` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true` (zostaje sugerowana).
- Ostrzeżenie w katalogu: „Zmiana zadziała po ponownym zalogowaniu; sam restart Eksploratora może nie wystarczyć.”
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): skutku samego restartu Eksploratora (`tools.restart-explorer`) nie sprawdzano. Nie sprawdzono na 25H2.

## Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-start-recommendations`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `privacy-start-recommendations` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). HKCU Administratora bez zmian, klucz `Explorer\Advanced` został (`KeyPresentAfterUndo`). Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

## Obserwacja skutku
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, sieć podłączona. Metoda: zmiana programem 4.0.9, zrzut menu Start przed zmianą, zaraz po zastosowaniu, po restarcie Eksploratora i po ponownym zalogowaniu. Wynik: skutku nie widać, bo już przed zmianą w menu Start nie było żadnych porad ani propozycji. Dlatego pozycja nie ma pola `effectAfter`, a ostrzeżenie zostaje.
- **Pro** (`DSO-EN-Pro`), 2026-12-27/28, build 26300.10251. Wynik: odznacza się tylko „Show tips and app recommendations” w ustawieniach menu Start, a sekcja „Recent” z ostatnimi plikami zostaje. Na Home z tym buildem nie mierzono.
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przełącznik zaleceń w Ustawieniach (Personalizacja > Start; UI Automation) po zapisie przez API i restarcie Eksploratora. Wynik: przełącznik „wyłączone”; w menu Start nie było treści tego typu, więc zmiany w menu nie widać. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.
