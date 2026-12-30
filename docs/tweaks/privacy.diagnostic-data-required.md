# privacy.diagnostic-data-required – Ogranicz dane diagnostyczne do wymaganych

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Test na VM 26H2 (Home i Pro) pokazał realny skutek (baner „zarządza organizacja”, wyszarzony przełącznik opcjonalnych danych). Opis mówi „ograniczenie do wymaganych danych diagnostycznych”, nie „wyłączenie telemetrii”.

## Co zmienia
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection`, wartość `AllowTelemetry`, **DWord**, ustawiana na `1`; `scope=machine`.
- Klucz `DataCollection` **istnieje na świeżej instalacji** (wartości `AllowTelemetry` w nim nie ma). Undo usuwa tylko wartość, klucz zostaje (sprawdza to test na VM, warunek `KeyPresentAfterUndo`).
- Poziom 1 = dane wymagane. Pozycja nie wyłącza wysyłania danych diagnostycznych.
- `AllowTelemetry=0` **nie wchodzi**: według MS poziom „Security” jest dostępny tylko w Windows Enterprise/Education, a na VM nie ma tych edycji, więc nie ma dowodu. Na Home/Pro MS opisuje 0 jak 1.
- Mechanizm użytkownika (przełącznik „Opcjonalne dane diagnostyczne”: `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection`, `AllowTelemetry` i `MaxTelemetryAllowed`, domyślnie 1/1) nie jest zmieniany; pozycja używa polityki.
- Polityka blokuje przełącznik opcjonalnych danych w Ustawieniach (nie wchodzą polityki `ConfigureTelemetryOptInSettingsUx` ani `DisableDiagnosticDataViewer`).

## Źródła
- Dokumentacja MS: strona Diagnostic Data (poziomy danych), polityka `System/AllowTelemetry` (Windows 10 1507+; Pro, Enterprise, Education), „Manage connections from Windows operating system components to Microsoft services” (rejestr: `HKLM\Software\Policies\Microsoft\Windows\DataCollection\AllowTelemetry`).
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (polski Windows), 2026-10-21: `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection` **istnieje**, `AllowTelemetry` **brak wartości**; przełącznik użytkownika `...\CurrentVersion\Policies\DataCollection` `AllowTelemetry`/`MaxTelemetryAllowed` = 1/1 (opcjonalne dane wyłączone).

## Detekcja i undo
- Detekcja: `AllowTelemetry` = DWORD 1 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = usunięcie wartości, klucz `DataCollection` zostaje); `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „To ograniczenie, a nie wyłączenie – Microsoft nadal otrzymuje dane wymagane.” Napis o organizacji w programie (`organizationNotice` = `settings`): „W Ustawieniach pojawi się napis, że niektórymi ustawieniami zarządza organizacja.”
- Przełącznik opcjonalnych danych w Ustawieniach jest wyszarzony do czasu cofnięcia.
- Restart nie jest wymagany (`requiresReboot=false`); Eksploratora też nie trzeba restartować.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt. Klucz `DataCollection` istniał przed zmianą i został po cofnięciu, a wartości `AllowTelemetry` po cofnięciu znowu nie ma.

## Obserwacja skutku
- **Home** (polski Windows), 2026-10-21. Metoda: UI Automation Ustawień (Prywatność i zabezpieczenia > Diagnostyka i opinie) i zrzuty po zapisie przez API rejestru. Wynik: baner „Niektórymi z tych ustawień zarządza Twoja organizacja” i „Twoja organizacja zezwala na wysyłanie tylko wymaganych danych diagnostycznych”, przełącznik opcjonalnych danych diagnostycznych wyszarzony. Po cofnięciu (wartość usunięta) baner znika, przełącznik znowu aktywny.
- **Pro** (polski Windows), 2026-10-21. Ta sama metoda i ten sam wynik.
