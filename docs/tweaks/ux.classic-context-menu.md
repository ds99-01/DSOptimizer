# ux.classic-context-menu – Przywróć klasyczne menu prawego przycisku myszy

## Werdykt 26H2
Portować: test na VM 26H2 (Home i Pro) pokazał realny skutek. Brak dokumentacji MS dla tych kluczy w naszym źródle, dowód: test na VM (obserwacja niżej). Od wersji 4.0.9 pozycja zapisuje dwa klucze, bo nowsze menu Windows 11 nie reaguje na sam pierwszy. Pozycja jest ręczna: `suggested=false`.

## Co zmienia
- `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`, **wartość domyślna** (pusta nazwa), **String** (REG_SZ), pusty ciąg; `scope=user` (hive zalogowanego użytkownika, nie konta Administratora).
- `HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32`, tak samo: **wartość domyślna**, **String**, pusty ciąg. Ten klucz działa na komputerach z nowszym menu Windows 11. Wersje do 4.0.8 zapisywały tylko pierwszy klucz.
- Na świeżym 26H2 nie ma ani kluczy `{86ca…}` i `{51668040…}`, ani ich podkluczy `InprocServer32`. Apply tworzy wszystkie, undo usuwa wszystkie (silnik zapisuje w snapshocie dla każdego wpisu najwyższy brakujący klucz i po przywróceniu brakującej wartości kasuje puste klucze od `InprocServer32` w górę do klucza z identyfikatorem).
- Apply nie restartuje Eksploratora. Menu zmienia się po restarcie Eksploratora: użyj akcji `tools.restart-explorer` albo zaloguj się ponownie.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457): zapis i cofnięcie przez API rejestru (.NET `RegistryKey`), obserwacja okna menu.
- Test na VM 26H2 z nowszym menu Windows 11, 2026-12-28 (Pro, build 26300.10251): porównanie pierwszego klucza, drugiego i obu razem (sekcja „Obserwacja skutku”).
- Drugi klucz: kod WinUtil, `functions/private/Set-WinUtilClassicContextMenu.ps1`, od 2026-11-18 (https://github.com/ChrisTitusTech/winutil/pull/5253, dostęp 2026-12-27). Przejęty jest sam identyfikator klucza, nie kod.

## Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `HKU\<SID>\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}` **brak klucza**, `...\InprocServer32` **brak klucza** (Home i Pro identycznie).
Odczyt z 2026-12-27/28: `...\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}` **brak klucza** (Pro, buildy 26300.9457 i 26300.10251; Home, build 26300.10251).

## Detekcja i undo
- Detekcja: wartość domyślna `InprocServer32` = pusty REG_SZ w obu miejscach -> `Applied`; tylko w jednym -> `Partial`; brak kluczy lub inne wartości -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = usunięcie wartości, a potem kluczy utworzonych przez apply); `original` = `<RemoveEntry>` to tylko fallback. Klucz, który istniał przed zmianą, zostaje. Jeśli drugi klucz był na komputerze już wcześniej (np. z innego narzędzia), „Cofnij” go zostawia, więc na nowszym menu Windows 11 klasyczne menu może pozostać.
- Po aktualizacji z wersji do 4.0.8 zastosowana pozycja ma stan `Partial`. Ponowne zastosowanie dopisuje drugi klucz i jego stan sprzed zmiany do tego samego wpisu journala, a undo usuwa oba klucze. Undo bez ponownego zastosowania też przywraca stan sprzed pierwszej zmiany. Pilnują tego testy silnika z rejestrem w pamięci.
- Obserwacja z pomiaru skryptem na VM (sam klucz `{86ca…}`): po cofnięciu `{86ca…}` i `InprocServer32` zostały usunięte, a po restarcie Eksploratora wróciło menu Windows 11. Ich usunięcie przez silnik potwierdził przypadek VM 2026-10-21 na Home i Pro (sekcja „Test VM”).

## Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=false`.
- Ostrzeżenie w katalogu: „Menu zmieni się po ponownym zalogowaniu (albo po restarcie Eksploratora w „Naprawach i narzędziach”).”
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): DSOptimizer sam Eksploratora nie restartuje (restart to pozycja `tools.restart-explorer`); wpisy w HKCU przesłaniają rejestrację menu Windows 11 dla tego konta, a cofnięcie przywraca stan sprzed zmiany.

## Test VM
Od wersji 4.0.9 przypadek `ux-classic-context-menu` sprawdza oba klucze: stan po apply, `KeyAbsentAfterUndo` dla `{86ca…}`, `{51668040…}` i ich podkluczy `InprocServer32`, `NotWrittenTo` dla HKCU Administratora. Przebieg z dwoma kluczami nie był jeszcze wykonany; przebiegi niżej dotyczą samego klucza `{86ca…}`.

Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `ux-classic-context-menu`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `ux-classic-context-menu` (`Flow=Full`) w `tests/vm/cases.psd1`: `KeyAbsentAfterUndo` dla `{86ca…}` i `{86ca…}\InprocServer32` (w `HKU\{UserSid}\…`), `NotWrittenTo` dla HKCU Administratora. Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Silnik po undo usunął oba klucze utworzone przez apply: `{86ca…}\InprocServer32` i `{86ca…}` (`KeyAbsentAfterUndo`). Po apply niezależny odczyt widział pustą wartość domyślną (`Exists`, `String`, dane puste), a detekcja `Applied`; po undo brak klucza i detekcja `NotApplied` (pusta wartość domyślna i brak klucza są rozróżniane). HKCU Administratora bez zmian.

## Obserwacja skutku
Nowsze menu Windows 11 („Customize menu”, „App extensions”, bez „Show more options”) jest włączane stopniowo: dwie VM z tym samym buildem 26300.10251 miały różne menu. Dlatego pozycja zapisuje oba klucze na każdym komputerze.

- **Pro** z nowszym menu (`DSO-EN-Pro`, EditionID `Professional`), 2026-12-28, build 26300.10251. Metoda: prawy klik na pulpicie i na pliku na pulpicie w sesji `dso`, zrzut ekranu i klasy okien, odczyt rejestru przy każdym stanie. Klucz `{86ca…}` zapisany przez DSOptimizer 4.0.8, klucz `{51668040…}` dopisany ręcznie. Wynik na pulpicie i na pliku taki sam: sam `{86ca…}` = dalej menu Windows 11, także po restarcie Eksploratora i po ponownym zalogowaniu; oba klucze przed restartem Eksploratora = menu Windows 11, po restarcie = klasyczne menu (`#32768`); sam `{51668040…}` po restarcie = klasyczne menu; bez kluczy = menu Windows 11.
- **Home** ze starszym menu (`DSO-PL-Home`, EditionID `Core`, „Pokaż więcej opcji”), 2026-12-28, build 26300.10251: sam klucz `{86ca…}` po ponownym zalogowaniu = klasyczne menu na pulpicie.
- **Pro** (`DSO-EN-Pro`), 2026-12-27, build 26300.9457: po restarcie Eksploratora klasyczne menu daje sam `{86ca…}` i oba klucze razem.
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9, **tylko starsze menu** („Show more options” / „Pokaż więcej opcji”). Wynik na pulpicie i na pliku: menu Windows 11 → klasyczne menu → po cofnięciu znowu menu Windows 11, za każdym razem po restarcie Eksploratora. Po aktualizacji z 4.0.8 pozycja pokazuje „częściowo”, a cofnięcie i ponowne zastosowanie nie zostawiają kluczy.
- Nowszego menu nie udało się w tym przebiegu wywołać, więc zapis obu kluczy programem 4.0.9 nie był na nim sprawdzony; dowodem dla nowszego menu jest pomiar z kluczem dopisanym ręcznie (wyżej).
- Cofnięcie bez wpisu w historii przywraca menu Windows 11, ale oba puste klucze CLSID zostają w rejestrze.
- Nie sprawdzono obu kluczy na Home z nowszym menu.

Wcześniejsze obserwacje (sam klucz `{86ca…}`):
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: prawy klik na pulpicie w sesji `dso` po restarcie Eksploratora, odczyt klasy otwartego okna menu. Wynik: z kluczem prawy klik na pulpicie otwiera okno klasy `#32768` (menu Win32); bez klucza otwiera się `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11). Po cofnięciu (oba klucze usunięte) i restarcie Eksploratora wraca menu Windows 11.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-11-01, build 26300.9457. Metoda: zwykły plik `.txt` na pulpicie konta `dso`, prawy klik na jego ikonie po restarcie Eksploratora, odczyt klas nowych okien (zrzut potwierdza menu pliku: „Otwórz”, „Edytuj”, „Właściwości”). Wynik: przed zmianą otwierają się okna `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11); z kluczem otwiera się okno klasy `#32768` (klasyczne menu Win32); po cofnięciu (oba klucze usunięte) i restarcie Eksploratora wraca menu Windows 11.
- **Pro** i **Home** (`DSO-26H2-Pro`, EditionID `Professional`, i `DSO-26H2-Home`, EditionID `Core`), 2026-11-01, build 26300.9457, sesja `dso`. Metoda: zwykły plik `.txt` w folderze `dso-menu` w Dokumentach (nie na pulpicie) otwartym w oknie Eksploratora oraz zwykły plik `.txt` na pulpicie, prawy klik na ikonie pliku, odczyt klas nowych okien (zrzuty potwierdzają menu pliku: „Otwórz”, „Edytuj”, „Właściwości”). Stan przed zmianą i z kluczem (po restarcie Eksploratora). Wynik w obu edycjach identyczny: prawy klik na pliku w oknie Eksploratora i na pulpicie otwiera przed zmianą okna `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11), a z kluczem okno klasy `#32768` (klasyczne menu Win32). Cofnięcie na tych dwóch edycjach tym pomiarem nie było powtarzane (obserwacja po cofnięciu: wiersze wyżej). Nie sprawdzono prawego kliknięcia na pustym miejscu w folderze ani na folderze.
