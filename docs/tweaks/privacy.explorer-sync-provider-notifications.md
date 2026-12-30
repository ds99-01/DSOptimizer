# privacy.explorer-sync-provider-notifications – Wyłącz powiadomienia dostawcy synchronizacji

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Pole „Pokaż powiadomienia dostawcy synchronizacji” w Opcjach Eksploratora plików przechodzi zapisem jednej wartości na odznaczone; test na VM 26H2 (Home i Pro) potwierdził stan pola. Samych powiadomień w Eksploratorze nie obserwowano.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (w silniku `HKU\<SID zalogowanego>`), wartość `ShowSyncProviderNotifications`, **DWord**, ustawiana na `0`; `scope=user`.
- Pole w Opcjach Eksploratora plików jest odznaczone od razu, także przed restartem Eksploratora.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-11-07 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET) i obserwacja w Opcjach Eksploratora plików (komunikaty okna i MSAA, zrzuty).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (gałąź master), plik `Regfiles/Disable_Windows_Suggestions.reg`, linie 28–30 (sekcja „Sync provider ads”); dostęp 2026-11-06.
- privacy.sexy: https://github.com/undergroundwires/privacy.sexy (gałąź master), plik `src/application/collections/windows.yaml`, linia 30489; dostęp 2026-11-06.
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (angielski Windows), 2026-11-07: klucz `Explorer\Advanced` istnieje, `ShowSyncProviderNotifications` **brak** (pole zaznaczone).

## Detekcja i undo
- Detekcja: `ShowSyncProviderNotifications` = DWORD 0 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie); `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `Explorer\Advanced` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`: zmienia jedno pole Opcji Eksploratora plików, utraty funkcji nie zaobserwowano.
- Bez ostrzeżeń w katalogu.

## Test VM
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** na Home (angielski Windows) i Pro (angielski i polski Windows). Test wykrył stan przed zmianą (`NotApplied`), zastosował pozycję (`Applied`), cofnął ją i znowu wykrył `NotApplied`. To test zapisu i cofnięcia; skutek opisuje „Obserwacja skutku”.

## Obserwacja skutku
- **Home** (angielski Windows), 2026-11-07. Metoda: Opcje Eksploratora plików, zakładka Widok, stan pola „Show sync provider notifications” („Pokaż powiadomienia dostawcy synchronizacji” w polskim Windows) przed zapisem, po zapisie, po restarcie Eksploratora i po cofnięciu. Wynik: przed zapisem pole zaznaczone (wartości brak); po zapisie odznaczone, tak samo po restarcie Eksploratora; po cofnięciu znowu zaznaczone.
- **Pro** (angielski Windows), 2026-11-07. Ta sama metoda i ten sam wynik.
- Nie sprawdzono: samych powiadomień dostawcy synchronizacji w oknie Eksploratora. Na VM OneDrive nie był używany i takich komunikatów nie było, więc dowodem jest stan pola w Opcjach Eksploratora plików.
