# ux.menu-delay – Szybsze otwieranie podmenu

## Werdykt 26H2
Portować: wartość `MenuShowDelay` istnieje na świeżym 26H2 jako `REG_SZ "400"` (VM), więc tweak ma realny, odczytywalny stan. Skutek zmierzony 2026-12-28 na Pro i Home: po ponownym zalogowaniu podmenu otwiera się po ok. 0,03 s zamiast ok. 0,4 s (sekcja „Obserwacja skutku”).

## Co zmienia
- `HKCU\Control Panel\Desktop`, wartość `MenuShowDelay`, typ **String** (REG_SZ, tekst z liczbą milisekund), `400` -> `10`.
- Zakres `scope=user`: katalog zapisuje do hive'u zalogowanego użytkownika interaktywnego, nie do HKCU konta Administratora.
- Skutek jest dopiero po wylogowaniu i ponownym zalogowaniu: Windows czyta tę wartość przy logowaniu, a restart Eksploratora nic nie zmienia. W katalogu pozycja ma `effectAfter: signIn`.

Wartość docelowa `"10"` pochodzi z poprzedniej wersji (`ux_menu`). Dokumentacja MS (archiwum TechNet) opisuje wartość tylko jako „milisekundy w zapisie dziesiętnym”, domyślnie 400, **bez podania dolnej i górnej granicy zakresu**. Źródło MS nie potwierdza więc, że `10` jest „właściwą” wartością; to świadomy wybór (praktycznie natychmiastowe podmenu, a niezerowe, bo wartość 0 bywa opisywana jako przyczyna przypadkowych otwarć podmenu – hint). WinUtil (hint) używa 200. Zmiana wartości to zmiana jednego pola w `ux.json`.

## Źródła
- https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-2000-server/cc978617(v=technet.10) – MS-archiwum, dostęp 2026-10-17: typ REG_SZ, zakres „milisekundy dziesiętnie”, domyślna 400, opis wartości.
- https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow – MS, dostęp 2026-10-17 (tylko streszczenie z wyszukiwania): `SPI_GETMENUSHOWDELAY`/`SPI_SETMENUSHOWDELAY`, wartość w ms. Katalog z tego API nie korzysta.
- https://raw.githubusercontent.com/ChristitusTech/winutil/main/config/tweaks.json – hint (WinUtil: 200, String, original 400), dostęp 2026-10-17.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.
- Test na VM 26H2 Pro i Home, 2026-12-28 (build 26300.10251): czas otwarcia podmenu zaraz po zmianie, po restarcie Eksploratora i po ponownym zalogowaniu.

## Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro (build 26300.9457), 2026-10-18, konto `dso`:
- `HKU\<SID>\Control Panel\Desktop\MenuShowDelay` = **REG_SZ `"400"`** (Home i Pro identycznie).

Nierozstrzygnięte (nie testowano): zachowanie systemu po usunięciu wartości.

## Detekcja i undo
- Detekcja: wartość `MenuShowDelay` (String) równa `"10"` = `Applied`; `"400"` albo brak wartości = `NotApplied`.
- Undo: przywraca wartość ze snapshotu zapisanego przy apply (typ String). Gdy snapshotu brak, fallback `original` = `"400"` (potwierdzone na VM).

## Ryzyka i ostrzeżenia
- `risk=safe`.
- Ostrzeżenie w katalogu: „Podmenu przyspieszą po ponownym zalogowaniu; restart Eksploratora nie wystarczy.” Podstawa: pomiar na VM (sekcja „Obserwacja skutku”).
- Część aplikacji Win32 może ignorować wartość (hint).

## Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `ux-menu-delay`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przebieg VM z 2026-10-18 (build 26300.9457), DSO-26H2-Home (Core) i DSO-26H2-Pro (Professional), oba **Passed**. Raporty lokalne, poza repozytorium; w przebiegu `main` testy na VM zaliczyły 140, 0 błędów, 10 pominiętych (Home i Pro identycznie).

Przypadek `ux-menu-delay` (`Flow=Full`, przebieg `main`), Home i Pro:
- Sprawdzono: `detect-before` = `NotApplied` (Setup ustawił `MenuShowDelay` = `"250"`, inaczej niż `original` `"400"`), `apply` kod 0, `detect-after-apply` = `Applied`, `undo` kod 0, `detect-after-undo` = `NotApplied`. `SnapshotBefore` zawiera `HKU\<SID>\Control Panel\Desktop\MenuShowDelay` String `"250"`, a `SnapshotDiff` (przed vs. po undo) jest pusty, więc undo przywróciło wartość ze snapshotu, nie z fallbacku `"400"`. Snapshot po apply = `"10"`. `NotWrittenToDiff` pusty: apply nie ruszył `HKCU` konta Administrator.
- Check: brak (pozycja rejestrowa). Restartu nie było (niewymagany w katalogu).
- W tym przebiegu nie sprawdzono czasu otwierania menu (przypadek sprawdza tylko zapis, detekcję i undo wartości); czas zmierzono osobno, niżej.

## Obserwacja skutku
- **Pro** (`DSO-EN-Pro`) i **Home** (`DSO-PL-Home`), 2026-12-28, build 26300.10251. Metoda: wartość opóźnienia odczytana z systemu (`SystemParametersInfo`) i czas otwarcia podmenu po najechaniu, w sesji `dso`, przed zmianą i po każdym kroku. Wynik na obu taki sam: przed zmianą, po zastosowaniu i po restarcie Eksploratora system dalej podaje 400 ms, a zmierzone podmenu otwierało się po 412–429 ms; po wylogowaniu i ponownym zalogowaniu system podaje 10 ms, a podmenu otwiera się po 32 ms.
- Nie sprawdzono, które programy ignorują to ustawienie.
