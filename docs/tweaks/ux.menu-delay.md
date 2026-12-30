# ux.menu-delay – Szybsze otwieranie podmenu

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Wartość `MenuShowDelay` istnieje na świeżym 26H2 jako `REG_SZ "400"` (VM), więc tweak ma realny, odczytywalny stan. Skutek zmierzony 2026-12-28 na Pro i Home: po ponownym zalogowaniu podmenu otwiera się po ok. 0,03 s zamiast ok. 0,4 s (sekcja „Obserwacja skutku”).

## Co zmienia
- `HKCU\Control Panel\Desktop`, wartość `MenuShowDelay`, typ **String** (REG_SZ, tekst z liczbą milisekund), `400` -> `10`.
- Zakres `scope=user`: katalog zapisuje do hive'u zalogowanego użytkownika interaktywnego, nie do HKCU konta Administratora.
- Skutek jest dopiero po wylogowaniu i ponownym zalogowaniu: Windows czyta tę wartość przy logowaniu, a restart Eksploratora nic nie zmienia. W katalogu pozycja ma `effectAfter: signIn`.

Wartość docelowa `"10"` pochodzi z poprzedniej wersji (`ux_menu`). Dokumentacja MS (archiwum TechNet) opisuje wartość tylko jako „milisekundy w zapisie dziesiętnym”, domyślnie 400, **bez podania dolnej i górnej granicy zakresu**. Źródło MS nie potwierdza więc, że `10` jest „właściwą” wartością; to świadomy wybór (praktycznie natychmiastowe podmenu, a niezerowe, bo wartość 0 bywa opisywana jako przyczyna przypadkowych otwarć podmenu – wskazówka). WinUtil używa 200.

## Źródła
- https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-2000-server/cc978617(v=technet.10) – MS-archiwum, dostęp 2026-10-17: typ REG_SZ, zakres „milisekundy dziesiętnie”, domyślna 400, opis wartości.
- https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow – MS, dostęp 2026-10-17 (tylko streszczenie z wyszukiwania): `SPI_GETMENUSHOWDELAY`/`SPI_SETMENUSHOWDELAY`, wartość w ms. Katalog z tego API nie korzysta.
- https://raw.githubusercontent.com/ChristitusTech/winutil/main/config/tweaks.json – wskazówka (WinUtil: 200, String, original 400), dostęp 2026-10-17.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.
- Test na VM 26H2 Pro i Home, 2026-12-28 (build 26300.10251): czas otwarcia podmenu zaraz po zmianie, po restarcie Eksploratora i po ponownym zalogowaniu.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18:
- `HKU\<SID>\Control Panel\Desktop\MenuShowDelay` = **REG_SZ `"400"`** (Home i Pro identycznie).

Nierozstrzygnięte (nie testowano): zachowanie systemu po usunięciu wartości.

## Detekcja i undo
- Detekcja: wartość `MenuShowDelay` (String) równa `"10"` = `Applied`; `"400"` albo brak wartości = `NotApplied`.
- Undo: przywraca wartość ze snapshotu zapisanego przy apply (typ String). Gdy snapshotu brak, fallback `original` = `"400"` (potwierdzone na VM).

## Ryzyka i ostrzeżenia
- `risk=safe`.
- Bez ostrzeżeń w katalogu. Że podmenu przyspieszają dopiero po ponownym zalogowaniu, mówi pole `effectAfter` = `signIn`. Podstawa: pomiar na VM (sekcja „Obserwacja skutku”).
- Uwaga w katalogu: „Część programów może to ustawienie ignorować.” Dotyczy części aplikacji Win32 (wskazówka).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, Home i Pro: przed zmianą `NotApplied` (test ustawił `"250"`, inaczej niż domyślne `"400"`), po zastosowaniu `Applied` (`"10"`), po cofnięciu `NotApplied` i z powrotem `"250"`. Cofnięcie przywróciło więc wartość sprzed zmiany, a nie zapasowe `"400"`. `HKCU` konta Administrator się nie zmieniło.
- W tym teście nie sprawdzono czasu otwierania menu; zmierzono go osobno, niżej.

## Obserwacja skutku
- **Pro** (angielski Windows) i **Home** (polski Windows), 2026-12-28, build 26300.10251. Metoda: wartość opóźnienia odczytana z systemu (`SystemParametersInfo`) i czas otwarcia podmenu po najechaniu, przed zmianą i po każdym kroku. Wynik na obu taki sam: przed zmianą, po zastosowaniu i po restarcie Eksploratora system dalej podaje 400 ms, a zmierzone podmenu otwierało się po 412–429 ms; po wylogowaniu i ponownym zalogowaniu system podaje 10 ms, a podmenu otwiera się po 32 ms.
- Nie sprawdzono, które programy ignorują to ustawienie.
