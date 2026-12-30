# Zapisy z testów: pozycje `privacy.*`, część 1 (od `privacy.activity-history` do `privacy.paint-ai`)

Pełne zapisy z testów na VM z 2026-10-21, 2026-11-05, 2026-11-07 i 2026-11-08 (Windows 11 26H2, build 26300.9457). Fragmenty są wycięte dosłownie
z opisów pozycji `docs/tweaks/privacy.*.md` 2026-12-30, gdy opisy skrócono. Każda sekcja to jedna pozycja, a śródtytuły to sekcje opisu,
z których pochodzi tekst. Aktualny opis pozycji jest w jej pliku w `docs/tweaks`; tutaj są zdania w brzmieniu sprzed skrócenia.

## privacy.activity-history

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft\Windows\System` istnieje, wszystkich trzech wartości **brak**.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: zapis trzech polityk przez API rejestru, strona `ms-settings:privacy-activityhistory` i lista „Privacy & security” w świeżym oknie Ustawień przed zapisem, po zapisie i po cofnięciu (20:28–20:29), potem powtórka z restartem VM po zapisie i po cofnięciu (21:04–21:10). Wynik: **nieobserwowalne**. `ms-settings:privacy-activityhistory` otwiera stronę główną Ustawień, a na liście „Privacy & security” nie ma pozycji „Activity history”; tak samo we wszystkich fazach, także po restarcie VM.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.

## privacy.advertising-id

### Co zmienia
- Pozycja zapisuje tylko te dwie wartości i **nie usuwa** wartości `Id` (REG_SZ) z `AdvertisingInfo\Id`. Przełącznik w Ustawieniach przy wyłączaniu usuwa dodatkowo `AdvertisingInfo\Id`. W osobnym pomiarze na VM zapis zawierał to usunięcie, więc samych wartości 0/0 bez usunięcia `Id` w nim nie sprawdzano. Sprawdził je test na VM (2026-10-21, Home i Pro): przy istniejącym `Id` przełącznik po apply tej pozycji (tylko 0/0) jest wyłączony, a po undo włączony (szczegóły w „Test VM”).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `Enabled` = 0, `Value` = 0, **brak** wartości `Id` (wyłączony po konfiguracji z pliku odpowiedzi); oba klucze istnieją. Na świeżej instalacji pozycja może więc od razu wykrywać się jako `Applied`. `original` w katalogu = 0 i 0 (tylko fallback).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-advertising-id`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-advertising-id` (`Flow=Full`) w `tests/vm/cases.psd1` (`NotWrittenTo` dla `HKCU` procesu Administratora, bo pozycja jest per użytkownik; `KeyPresentAfterUndo`, bo klucz istnieje na świeżej instalacji). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Testowa wartość `Id` (String `dso-test`) istniała po apply i po undo bez zmian (snapshot przed = po), `Enabled` i `Value` wróciły do 1 ze snapshotu, oba klucze zostały (`KeyPresentAfterUndo`). Osobne sprawdzenie stanu przełącznika (2026-10-21, Home i Pro, CLI `--apply`/`--undo` + UI Automation strony `ms-settings:privacy-general`, `AutomationId` `SystemSettings_Privacy_AdvertisingIdEnabled_ToggleSwitch`, Ustawienia zamykane przed każdym odczytem): przed apply (1/1, `Id`=`dso-test`) przełącznik `On`, po apply (0/0) `Off`, po undo (1/1) `On`; detekcja po apply `Applied`, `user.isCertain`=true. Na Pro Windows sam zastąpił testowe `Id` nowym identyfikatorem (32 znaki hex) między odczytem przed apply (z otwartymi Ustawieniami) a odczytem po apply; DSOptimizer `Id` nie zapisuje, a w przebiegu `Invoke-VmTests` (bez otwierania Ustawień) `Id` na obu VM zostało bez zmian. Surowy wynik: poza gitem. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: przełącznik identyfikatora reklamowego w Ustawieniach (UI Automation) po zapisie przez API. Wynik: domyślnie już wyłączony (0/0, bez `Id`); zapis 1/1 włącza przełącznik, zapis 0/0 wyłącza. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.ai-service-fabric

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: usługa `WSAIFabricSvc` („Windows AI Components Host”) ma typ uruchomienia automatyczny (Auto) i działa (Running) we własnym procesie `svchost.exe -k WSAIFabricSvcGroup -p`.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: tylko odczyt stanu usługi oraz pamięci i czasu CPU jej procesu po 4 min bezczynności, bez zapisu; potem powrót VM do punktu kontrolnego. Wynik: usługa Auto, Running; **1,8 MB** pamięci prywatnej (zestaw roboczy 9,4 MB), **0,0 s** czasu CPU (liczby pamięci i CPU zapisane raz dla obu VM, bez rozbicia na Home i Pro).
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.

## privacy.click-to-do

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: poszukiwanie punktu wejścia, procesu i strony w Ustawieniach przed i po zapisie polityki oraz restarcie Eksploratora. Wynik: **brak skutku do pokazania**, funkcja jest niedostępna już przed zmianą (VM bez NPU).
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.consumer-features

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki, przegląd Start i Ustawień, restart VM. Wynik: **brak skutku** dla zalogowanego konta (przypięte WhatsApp, LinkedIn, Solitaire zostają, Ustawienia bez zmian), także po restarcie VM.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.copilot-policy

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki przez API rejestru, restart Eksploratora, klawisz Win+C i przycisk na pasku w sesji `dso`. Wynik: **brak skutku**, aplikacja Copilot (preinstalowana i przypięta) dalej otwiera się przez Win+C, a przycisk zostaje.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Wynik: **brak skutku do pokazania**, bo na świeżym Pro nie ma aplikacji Copilot (nie ma czego wyłączać).

## privacy.copilot-taskbar-button

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `Explorer\Advanced` konta istnieje, wartości `ShowCopilotButton` **brak**. Na Home jest przypięta aplikacja „Copilot” (`Microsoft.Copilot`), na Pro tej aplikacji nie ma, jest przypięta „Microsoft 365 Copilot”.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: zapis wartości przez API rejestru, pasek zadań przed zapisem, po zapisie, po restarcie Eksploratora i po cofnięciu (20:52–20:53). Wynik: **brak skutku**. Osobnego przycisku Copilot na pasku nie ma w żadnej fazie; przypięta aplikacja „Copilot” (po polsku „Copilot — przypięto”) zostaje po zapisie i po restarcie Eksploratora.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda. Wynik: **brak skutku**. Osobnego przycisku Copilot nie ma w żadnej fazie; aplikacji Copilot nie ma, przypięta „Microsoft 365 Copilot” bez zmian.

## privacy.diagnostic-data-required

### Co zmienia
- Klucz `DataCollection` **istnieje na świeżej instalacji** (wartości `AllowTelemetry` w nim nie ma). Undo usuwa tylko wartość, klucz zostaje (przypadek VM: `KeyPresentAfterUndo`).
- `AllowTelemetry=0` **nie wchodzi**: według MS poziom „Security” jest dostępny tylko w Windows Enterprise/Education, a na VM nie ma tych edycji, więc nie ma dowodu (zasada dowodu). Na Home/Pro MS opisuje 0 jak 1.

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection` **istnieje**, `AllowTelemetry` **brak wartości**; przełącznik użytkownika `...\CurrentVersion\Policies\DataCollection` `AllowTelemetry`/`MaxTelemetryAllowed` = 1/1 (opcjonalne dane wyłączone).

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): przełącznik opcjonalnych danych w Ustawieniach jest wyszarzony do czasu cofnięcia.
- Brak restartu (żaden restart nie jest wymagany, `requiresReboot=false`); Eksploratora nie trzeba restartować.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-diagnostic-data-required`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-diagnostic-data-required` (`Flow=Full`) w `tests/vm/cases.psd1`: `KeyPresentAfterUndo` dla `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection` (klucz istnieje na świeżej instalacji, wartość po undo nie istnieje). Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Klucz `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection` istniał przed apply i przetrwał undo (`KeyPresentAfterUndo`), a `AllowTelemetry` po undo znowu nie istnieje. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: UI Automation Ustawień (Prywatność i zabezpieczenia > Diagnostyka i opinie) i zrzuty po zapisie przez API rejestru. Wynik: baner „Niektórymi z tych ustawień zarządza Twoja organizacja” i „Twoja organizacja zezwala na wysyłanie tylko wymaganych danych diagnostycznych”, przełącznik opcjonalnych danych diagnostycznych wyszarzony. Po cofnięciu (wartość usunięta) baner znika, przełącznik znowu aktywny.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.diagtrack

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: `DiagTrack` typ startu **Automatic**, stan **Running**; `original` w katalogu = Automatic.

### Ryzyka i ostrzeżenia
- Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj): na VM (Home i Pro) wyszukiwanie Windows Update po restarcie z wyłączoną usługą działało (WUA `Search`: ResultCode=2, 4 aktualizacje, bez błędu). To jedna obserwacja, nie gwarancja.
- Znane ograniczenie silnika (odroczone): usługę zatrzymuje tylko wtedy, gdy jest `Running`; usługa jeszcze startująca w chwili apply może działać do restartu. Typ startu to `Disabled` w obu przypadkach.
- Zysku wydajności nie mierzono (wcześniej w programie: „Zysku wydajności nie zmierzono”; od 2026-10-26 opis mówi tylko, co się zmienia).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-diagtrack`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-diagtrack` (`Flow=Full`) w `tests/vm/cases.psd1`: niepusty `Snapshot` usługi `DiagTrack` (stan przed = stan po undo), po apply `Disabled` + `Stopped`, po undo `Automatic` + `Running`. Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Po apply usługa `Disabled` + `Stopped` (`Start`=4), po undo typ startu ze snapshotu: `Auto` + `Running` (`Start`=2), jak przed apply. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: stan usługi (typ startu, uruchomienie) po zmianie i po restarcie VM; Windows Update Agent `Search("IsInstalled=0 and Type='Software'")` po restarcie. Wynik: usługa zatrzymana i nie startuje po restarcie; wyszukiwanie: ResultCode=2 (powodzenie), 4 aktualizacje, bez błędu. Po cofnięciu: Automatic i Running.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.edge-copilot

### Werdykt 26H2
Portować jako pozycję **niesugerowaną**: sześć polityk Edge zapisywanych razem; test na VM 26H2 (Home i Pro) pokazał, że z paska narzędzi Edge znika przycisk „Chat” / „Czat” (Copilot). Której z sześciu polityk to zasługa, nie rozdzielano; pozostałe nie miały osobnej obserwacji, ich działanie opisują strony Microsoftu. Wariant bez `HubsSidebarEnabled`: test z tymi sześcioma politykami dał ten sam skutek co test z siedmioma, więc pozycja nie chowa paska bocznego Edge. Niesugerowana, bo Edge traktuje te ustawienia jako polityki zarządzane przez organizację.

### Co zmienia
- `HubsSidebarEnabled` (w źródłach razem z tymi politykami) nie wchodzi: po jej wyłączeniu Edge w ogóle nie pokazuje paska bocznego („If you disable this policy, the Sidebar is never shown.”), a bez niej skutek był ten sam (przycisk „Chat” znika). Ta sama strona mówi: „As of Microsoft Edge version 141, the Microsoft365CopilotChatIconEnabled policy is the only means of controlling the display of Copilot in the toolbar.”.
- Na świeżym 26H2 nie ma klucza `Edge` (klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje). Apply tworzy klucz, undo usuwa wartości. Klucz `Edge` znika przy cofnięciu tylko wtedy, gdy powstał przy zmianie i jest pusty; gdy są w nim wartości innej pozycji Edge, zostaje (program zgłasza to ostrzeżeniem).

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje, klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i wszystkich sześciu wartości **brak** (na pasku narzędzi Edge przycisk „Chat”).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `Edge`, jeśli utworzyło go apply i jest pusty (`KeyAbsentAfterUndo`); gdy są w nim wartości innej pozycji Edge, klucz zostaje, a program zgłasza to ostrzeżeniem. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies\Microsoft` istniał przed apply i zostaje (`KeyPresentAfterUndo`).
- Klucz `Edge` jest wspólny z innymi pozycjami Edge (np. `privacy.edge-shopping-recommendations`); gdy przed apply istniał z wartościami innej pozycji, undo zostawia klucz i te wartości. Ten sam mechanizm sprawdza przypadek VM `privacy-edge-shared-key` (dla `privacy.edge-newtab-content`).

### Test VM
Przypadek `privacy-edge-copilot` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
Edge uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (przełącznik Chromium, nie polityka; bez niej ekran powitalny zasłaniał stronę), pasek narzędzi i strona `edge://newtab` (UI Automation, zrzuty) oraz tabela `edge://policy`, przed zapisem, po zapisie i po cofnięciu. Edge 157.0.4341.42 we wszystkich fazach.
- **Home** (`DSO-EN-Home`), 2026-11-07, 20:44–20:48.
  - Siedem polityk z `HubsSidebarEnabled`. Wynik: przed zapisem przyciski „Chat” i „Copilot menu”; po zapisie ani „Chat”, ani „Copilot menu”; po cofnięciu „Chat”.
  - Sześć polityk bez `HubsSidebarEnabled` (wariant pozycji). Wynik: przed zapisem „Chat”; po zapisie brak; po cofnięciu „Chat”.
  - W `edge://policy` każda z sześciu polityk: `false`, Platform, Device, Mandatory, status OK.
- **Pro** (`DSO-EN-Pro`), 2026-11-07, 20:44–20:48.
  - Siedem polityk z `HubsSidebarEnabled`. Wynik: przed zapisem „Chat”; po zapisie ani „Chat”, ani „Copilot menu”; po cofnięciu „Chat”.
  - Sześć polityk bez `HubsSidebarEnabled`. Wynik: przed zapisem „Chat”; po zapisie brak; po cofnięciu „Chat” i „Copilot menu”. `edge://policy` jak na Home.

## privacy.edge-diagnostic-data

### Co zmienia
- Na świeżym 26H2 nie ma klucza `Edge` (klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje). Apply tworzy klucz, undo usuwa wartości. Klucz `Edge` znika przy cofnięciu tylko wtedy, gdy powstał przy zmianie i jest pusty; gdy są w nim wartości innej pozycji Edge, zostaje (program zgłasza to ostrzeżeniem).

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje, klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i wszystkich trzech wartości **brak** (w ustawieniach Edge „Required diagnostic data” jako tekst bez przełącznika, „Send optional diagnostic data…” wyłączone i nieaktywne, „Feedback” wyłączone i aktywne). Stan „Feedback” odczytano tylko na Home; na Pro strona nie zdążyła się wczytać.

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `Edge`, jeśli utworzyło go apply i jest pusty (`KeyAbsentAfterUndo`); gdy są w nim wartości innej pozycji Edge, klucz zostaje, a program zgłasza to ostrzeżeniem. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies\Microsoft` istniał przed apply i zostaje (`KeyPresentAfterUndo`).
- Klucz `Edge` jest wspólny z innymi pozycjami Edge (np. `privacy.edge-shopping-recommendations`); gdy przed apply istniał z wartościami innej pozycji, undo zostawia klucz i te wartości. Ten sam mechanizm sprawdza przypadek VM `privacy-edge-shared-key` (dla `privacy.edge-newtab-content`).

### Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=false`: `DiagnosticData` = 0 wyłącza także wymagane dane diagnostyczne Edge („'Off' turns off required and optional diagnostic data collection”), a Microsoft tego nie zaleca („Off (Not recommended)”). Wartość `0` zostaje, bo tak zapisują ją źródła i z nią test dał skutek; wartości `1` („RequiredData”) nie sprawdzano.
- Brzmienia ustawień Edge i informacji o organizacji po polsku nie odczytano (polska VM nie miała zapisu), dlatego teksty programu po polsku opisują je bez cytatu; po angielsku: „Required diagnostic data”, „Send optional diagnostic data to improve Microsoft products”, „Feedback”, „This setting is managed by your organization”.

### Test VM
Przypadek `privacy-edge-diagnostic-data` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
Edge uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (przełącznik Chromium, nie polityka; bez niej ekran powitalny zasłaniał stronę), strony `edge://settings/?search=…` (UI Automation, zrzuty) i tabela `edge://policy`, przed zapisem, po zapisie i po cofnięciu.
- **Home** (`DSO-EN-Home`), 2026-11-07.
  - `DiagnosticData` i `PersonalizationReportingEnabled` zapisane razem (20:59–21:02; strona `edge://settings/?search=diagnostic`; Edge 157.0.4341.42). Wynik: przed zapisem „Required diagnostic data” jako tekst bez przełącznika, „Send optional diagnostic data…” wyłączone i nieaktywne; po zapisie pojawia się przełącznik „Required diagnostic data” wyłączony, nieaktywny, z „This setting is managed by your organization”, a przy „Send optional diagnostic data…” też ten napis; po cofnięciu jak przed zapisem. W `edge://policy`: `DiagnosticData` `0`, `PersonalizationReportingEnabled` `false`; obie Platform, Device, Mandatory, status OK.
  - `UserFeedbackAllowed` osobno (21:02–21:04; strona `edge://settings/?search=feedback`; Edge 157.0.4341.42). Wynik: przed zapisem „Feedback” wyłączone i aktywne; po zapisie wyłączone, nieaktywne, z „This setting is managed by your organization.”; po cofnięciu wyłączone i aktywne. Ustawienie jest wyłączone już na czystej VM, więc skutkiem jest jego zablokowanie. W `edge://policy`: `false`, Platform, Device, Mandatory, status OK.
- **Pro** (`DSO-EN-Pro`), 2026-11-07.
  - `DiagnosticData` i `PersonalizationReportingEnabled` (20:59–21:02; Edge 152.0.4191.66 przed zapisem, 157.0.4341.42 po zapisie i po cofnięciu). Ten sam wynik co na Home; `edge://policy` jak na Home.
  - `UserFeedbackAllowed` (21:02–21:04; Edge 157.0.4341.42). Po zapisie i po cofnięciu ten sam wynik co na Home; fazy przed zapisem na Pro nie odczytano (strona nie zdążyła się wczytać). `edge://policy` jak na Home.
- Skutek pokazały ustawienie danych diagnostycznych (`DiagnosticData`) i ustawienie opinii (`UserFeedbackAllowed`). `PersonalizationReportingEnabled` nie miało osobnej obserwacji: wyszukiwanie „personalization” zwracało we wszystkich fazach tylko „Manage your history, privacy and personalization settings.”, a ustawienie „Allow Microsoft to save your browsing activity… to personalize…” było wyłączone już na czystej VM i się nie zmieniło (status OK w `edge://policy`, działanie według strony Microsoftu).
- Pierwsze podejście (20:40–20:44, strona `edge://settings/privacy`) nie pokazało tych ustawień, bo w Edge 157 ta strona jest tylko spisem podstron.
- Nie sprawdzono: samego wysyłania danych diagnostycznych z Edge (ruch sieciowy) ani wartości `1` polityki `DiagnosticData`.

## privacy.edge-newtab-content

### Co zmienia
- Na świeżym 26H2 nie ma klucza `Edge` (klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje). Apply tworzy klucz, undo usuwa wartości. Klucz `Edge` znika przy cofnięciu tylko wtedy, gdy powstał przy zmianie i jest pusty; gdy są w nim wartości innej pozycji Edge, zostaje (program zgłasza to ostrzeżeniem).

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje, klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i obu wartości **brak** (na nowej karcie kanał MSN i sześć domyślnych kafelków).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `Edge`, jeśli utworzyło go apply i jest pusty (`KeyAbsentAfterUndo`); gdy są w nim wartości innej pozycji Edge, klucz zostaje, a program zgłasza to ostrzeżeniem. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies\Microsoft` istniał przed apply i zostaje (`KeyPresentAfterUndo`).
- Klucz `Edge` jest wspólny z innymi pozycjami Edge (np. `privacy.edge-shopping-recommendations`); gdy przed apply istniał z wartościami innej pozycji, undo zostawia klucz i te wartości. Pilnuje tego osobny przypadek VM `privacy-edge-shared-key`.

### Test VM
Przypadek `privacy-edge-newtab-content` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): oba przypadki **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji. Przypadek `privacy-edge-shared-key` (`Flow=Full`) sprawdza, że cofnięcie tej pozycji zostawia klucz `Edge` i wartość `EdgeShoppingAssistantEnabled` zapisaną wcześniej (`KeyPresentAfterUndo`, `SnapshotDiff` pusty).

### Obserwacja skutku
Edge uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (przełącznik Chromium, nie polityka; bez niej ekran powitalny zasłaniał stronę), strona `edge://newtab` (UI Automation, zrzuty) i tabela `edge://policy`, przed zapisem, po zapisie i po cofnięciu. Treść MSN i nazwy kafelków były po polsku na obu VM (lokalizacja po adresie IP).
- **Home** (`DSO-EN-Home`), 2026-11-07.
  - `NewTabPageContentEnabled` (20:35–20:37; Edge 152.0.4191.66 przed i po zapisie, 157.0.4341.42 po cofnięciu). Wynik: przed zapisem kanał MSN (m.in. „Odkrywaj”, „Ustawienia kanału informacyjnego”, artykuły, reklamy produktów); po zapisie kanału nie ma (elementy UI Automation 219 → 72); po cofnięciu kanał wraca. W `edge://policy`: `false`, Platform, Device, Mandatory, status OK.
  - `NewTabPageHideDefaultTopSites` (20:37–20:39; Edge 157.0.4341.42). Wynik: przed zapisem kafelki Microsoft 365, Booking.com, Allegro, Rtv Euro Agd, Mediamarkt, LinkedIn; po zapisie tylko Microsoft 365. W `edge://policy`: `true`, Platform, Device, Mandatory, status OK. Fazy po cofnięciu na Home nie odczytano: okno logowania OneDrive i powiadomienie zasłoniły Edge, a UI Automation nie zwróciło kafelków ani tabeli polityk.
- **Pro** (`DSO-EN-Pro`), 2026-11-07.
  - `NewTabPageContentEnabled` (20:35–20:37; Edge 152.0.4191.66 przed zapisem, 157.0.4341.42 po zapisie i po cofnięciu). Ten sam wynik co na Home (elementy UI Automation 218 → 71); w `edge://policy` jak na Home.
  - `NewTabPageHideDefaultTopSites` (powtórka 21:12–21:14; Edge 152.0.4191.66). Wynik: po zapisie tylko Microsoft 365; po cofnięciu Microsoft 365, Booking.com, Allegro, Rtv Euro Agd, Mediamarkt, LinkedIn; w `edge://policy` jak na Home. Pierwsze podejście na Pro (20:37–20:39) pokazało przed zapisem sześć kafelków i po zapisie jeden, ale okno Ustawień zasłoniło wtedy `edge://policy`, dlatego powtórka.

## privacy.edge-prompts-default-browser

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i obu wartości **brak**. Edge jest przeglądarką domyślną („Microsoft Edge is your default browser”, przycisk „Make default” nieaktywny).

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: zapis obu polityk przez API rejestru; Edge 157.0.4341.42 uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (przełącznik Chromium, nie polityka; bez niej ekran powitalny zasłaniał stronę); strony `edge://settings/defaultBrowser` i `edge://policy` przed zapisem, po zapisie i po cofnięciu (20:39–20:41). Wynik: **nieobserwowalne**. Monitu o przeglądarkę domyślną nie było w żadnej fazie; Edge był na VM przeglądarką domyślną, a skrypt nie rozstrzyga, czy polityki działają. Obie polityki miały w `edge://policy` status OK.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda (20:39–20:41, Edge 157.0.4341.42) i ten sam wynik.

## privacy.edge-shopping-recommendations

### Co zmienia
- Na świeżym 26H2 nie ma klucza `Edge` (klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje). Apply tworzy klucz, undo usuwa wartości. Klucz `Edge` znika przy cofnięciu tylko wtedy, gdy powstał przy zmianie i jest pusty; gdy są w nim wartości innej pozycji Edge, zostaje (program zgłasza to ostrzeżeniem).

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKLM\SOFTWARE\Policies\Microsoft` istnieje, klucza `HKLM\SOFTWARE\Policies\Microsoft\Edge` i wszystkich trzech wartości **brak** (ustawienie zakupów w Edge włączone i aktywne).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie) i usuwa klucz `Edge`, jeśli utworzyło go apply i jest pusty (`KeyAbsentAfterUndo`); gdy są w nim wartości innej pozycji Edge, klucz zostaje, a program zgłasza to ostrzeżeniem. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies\Microsoft` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Ryzyka i ostrzeżenia
- Polityki widać w `edge://policy` jako ustawione dla urządzenia. Brzmienia tej informacji i ustawienia zakupów po polsku nie odczytano (polska VM nie miała zapisu), dlatego teksty programu po polsku opisują je bez cytatu; po angielsku: „This setting is managed by your organization.” przy „Save time and money with Shopping in Microsoft Edge”.

### Test VM
Przypadek `privacy-edge-shopping-recommendations` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07, 20:56–20:59. Metoda: Edge uruchamiany od nowa w każdej fazie z flagą `--no-first-run` (przełącznik Chromium, nie polityka; bez niej ekran powitalny zasłaniał stronę), strona `edge://settings/?search=shopping` (UI Automation, zrzuty) i tabela `edge://policy`, przed zapisem, po zapisie i po cofnięciu. Edge 152.0.4191.66 przed zapisem, 157.0.4341.42 po zapisie i po cofnięciu (aktualizacja w trakcie, z siecią). Wynik: przed zapisem „Save time and money with Shopping in Microsoft Edge” włączone i aktywne; po zapisie wyłączone, nieaktywne, obok „This setting is managed by your organization.”; po cofnięciu znowu włączone i aktywne. W `edge://policy` każda z trzech polityk: `false`, Platform, Device, Mandatory, status OK.
- **Pro** (`DSO-EN-Pro`), 2026-11-07, 20:56–20:59. Ta sama metoda i ten sam wynik; Edge 152.0.4191.66 we wszystkich fazach.
- Pierwsze podejście (20:32–20:35, strony `edge://settings` i `edge://newtab`) nie pokazało różnic, bo strona główna ustawień w tej wersji Edge nie ma ustawienia zakupów; polityki miały już wtedy status OK.

## privacy.explorer-sync-provider-notifications

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `Explorer\Advanced` istnieje, `ShowSyncProviderNotifications` **brak** (pole zaznaczone).

### Detekcja i undo
- Klucz `Explorer\Advanced` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Test VM
Przypadek `privacy-explorer-sync-provider-notifications` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: Opcje Eksploratora plików, zakładka Widok, stan pola „Show sync provider notifications” („Pokaż powiadomienia dostawcy synchronizacji” w polskim Windows) przed zapisem, po zapisie, po restarcie Eksploratora i po cofnięciu. Wynik: przed zapisem pole zaznaczone (wartości brak); po zapisie odznaczone, tak samo po restarcie Eksploratora; po cofnięciu znowu zaznaczone.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.

## privacy.feedback-notifications

### Co zmienia
- Klucz `DataCollection` **istnieje na świeżej instalacji**; undo usuwa tylko wartość, klucz zostaje (przypadek VM: `KeyPresentAfterUndo`).

### Wartości domyślne na świeżym 26H2
Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro, 2026-10-21: klucz `DataCollection` istnieje, `DoNotShowFeedbackNotifications` **brak wartości** (lista „Częstotliwość opinii” widoczna).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `privacy-feedback-notifications`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przypadek `privacy-feedback-notifications` (`Flow=Full`) w `tests/vm/cases.psd1`: `KeyPresentAfterUndo` dla `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection`. Przebieg na VM 2026-10-21 (`Invoke-VmTests.ps1`): **DSO-26H2-Home i DSO-26H2-Pro – zaliczony**, kroki detect `NotApplied` → apply `Applied` → detect `Applied` → undo `Undone` → detect `NotApplied`, stan po apply potwierdzony niezależnym odczytem, stan końcowy = stan przed (`SnapshotDiff` pusty). Klucz `DataCollection` przetrwał undo (`KeyPresentAfterUndo`), `DoNotShowFeedbackNotifications` po undo nie istnieje. Osobny pomiar na VM z 2026-10-21 przeszedł na Home i Pro.

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`, EditionID `Core`), 2026-10-21. Metoda: UI Automation Ustawień (Diagnostyka i opinie) i zrzuty po zapisie przez API rejestru. Wynik: baner „zarządza organizacja”, lista „Częstotliwość opinii” znika ze strony; samych powiadomień nie obserwowano. Po cofnięciu lista wraca, baner znika.
- **Pro** (`DSO-26H2-Pro`, EditionID `Professional`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.inking-typing-improve

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07 (przed jakimkolwiek kliknięciem), Home i Pro tak samo: klucze `InputPersonalization`, `InputPersonalization\TrainedDataStore` i `Personalization\Settings` istnieją; `RestrictImplicitInkCollection` = 0, `RestrictImplicitTextCollection` = 0, `HarvestContacts` = 1, `AcceptedPrivacyPolicy` = 1 (przełącznik włączony).

### Detekcja i undo
- Wszystkie trzy klucze istniały przed apply i zostają (`KeyPresentAfterUndo`).

### Ryzyka i ostrzeżenia
- Czy słownik faktycznie znika i czy cofnięcie go przywraca: nie sprawdzono (na VM słownik był pusty).
- Pozycja nie zapisuje `UserDictKey` ani `UserDictName` (`HKCU\Software\Microsoft\Input\Personalization`), które przełącznik Windows zmienia przy wyłączaniu, więc czy sam zapis czterech wartości pozycji czyści słownik: nie sprawdzono.

### Test VM
Przypadki `privacy-inking-typing-improve` i `privacy-inking-typing-improve-prev-value` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): oba przypadki **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07, 20:29–20:30. Metoda: strony `ms-settings:privacy-speechtyping` i `ms-settings:privacy-feedback` w świeżym oknie Ustawień (UI Automation, zrzuty), przełącznik „Custom inking and typing dictionary” („Niestandardowe pisanie odręczne i słownik pisania” w polskim Windows) przed zapisem, po zapisie i po cofnięciu. Wynik: przed zapisem włączony; po zapisie wyłączony; po cofnięciu włączony. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-EN-Pro`), 2026-11-07, 20:29–20:31. Ta sama metoda i ten sam wynik.
- Nie sprawdzono: czy słownik użytkownika faktycznie znika i czy cofnięcie go przywraca (na VM słownik był pusty), ani samych sugestii przy pisaniu.

## privacy.limit-diagnostic-log-collection

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki i przegląd strony Diagnostyka i opinie w Ustawieniach. Wynik: **brak powtarzalnego skutku** (w odczycie „po” nic; jeden niejednoznaczny odczyt po cofnięciu: wyszarzony przełącznik).
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda. Wynik: **brak skutku**.

## privacy.limit-dump-collection

### Obserwacja skutku
- **Home** (`DSO-26H2-Home`), 2026-10-21. Metoda: zapis polityki i przegląd strony Diagnostyka i opinie w Ustawieniach. Wynik: **brak skutku**.
- **Pro** (`DSO-26H2-Pro`), 2026-10-21. Ta sama metoda i ten sam wynik.

## privacy.lockscreen-spotlight

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `ContentDeliveryManager` istnieje, `SubscribedContent-338387Enabled` **brak** (lista = Windows spotlight); `RotatingLockScreenOverlayEnabled` = 1 (tej wartości pozycja nie zmienia).

### Detekcja i undo
- Klucz `ContentDeliveryManager` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Test VM
Przypadek `privacy-lockscreen-spotlight` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: strona `ms-settings:lockscreen` w świeżym oknie Ustawień (UI Automation, zrzuty) przed zapisem samej wartości `SubscribedContent-338387Enabled`, po zapisie i po cofnięciu. Wynik: przed zapisem lista „Personalize your lock screen” („Personalizuj ekran blokady” w polskim Windows) = „Windows spotlight” („W centrum uwagi Windows”), pola „fun facts” brak; po zapisie lista = „Picture”, pojawiają się „Choose a photo”, „Browse photos” i pole „Get fun facts…” wyłączone; po cofnięciu znowu „Windows spotlight”, pola „fun facts” brak. Wcześniejszy przebieg z obiema wartościami naraz dał ten sam wynik.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.
- Nie sprawdzono: zmiany samego obrazu ekranu blokady. Podgląd na stronie był taki sam przed zapisem i po zapisie (domyślny obraz Windows), a ekranu blokady nie wywołano, bo zablokowałby sesję obserwacji. Na aktywowanym Windows strona może wyglądać inaczej. Polskiego brzmienia pozycji „Picture” nie odczytano.

## privacy.notepad-ai

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKLM\SOFTWARE\Policies` istnieje, klucza `HKLM\SOFTWARE\Policies\WindowsNotepad` i wartości `DisableAIFeatures` **brak** (w Notatniku przycisk „Writing tools”).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie; wartość, która już była, wraca) i usuwa klucz `WindowsNotepad`, jeśli utworzyło go apply i jest pusty (`KeyAbsentAfterUndo`). `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Test VM
Przypadek `privacy-notepad-ai` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07, 20:50–20:51. Wynik: przed zapisem przycisk „Writing tools” jest; po zapisie go nie ma; po cofnięciu jest. Notatnik uruchomił się i działał po 10 s w każdej fazie, czyli po zmianie Notatnik się uruchamia.
- **Pro** (`DSO-EN-Pro`), 2026-11-07, 20:50–20:51. Ten sam wynik co na Home; po zmianie Notatnik się uruchamia i działa po 10 s.

## privacy.online-speech

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucz `HKCU\Software\Microsoft\Speech_OneCore` istnieje, kluczy `Speech_OneCore\Settings` i `Settings\OnlineSpeechPrivacy` oraz wartości `HasAccepted` **brak** (przełącznik rozpoznawania mowy online wyłączony).

### Detekcja i undo
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie, 1 = przełącznik włączony) i usuwa klucz `Settings` z `OnlineSpeechPrivacy`, jeśli utworzyło je apply (`KeyAbsentAfterUndo`); `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `Speech_OneCore` istniał przed apply i zostaje (`KeyPresentAfterUndo`).

### Test VM
Przypadek `privacy-online-speech` (`Flow=Full`) w `tests/vm/cases.psd1`; przebieg VM z 2026-11-08 (build 26300.9457, `Invoke-VmTests.ps1`): **Passed** na `DSO-EN-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional). Pełne przebiegi: 915 zaliczonych, 2 błędy, 25 pominiętych na obu VM angielskich oraz 917 zaliczonych, 0 błędów, 25 pominiętych na polskiej. Oba błędy dotyczyły przypadków dwóch pozycji powiadomień (`privacy.toast-suggested`, `privacy.toast-backup-reminder`; opis w ich dokumentacji), nie tej pozycji.

### Obserwacja skutku
Strona `ms-settings:privacy-speech` w świeżym oknie Ustawień (UI Automation, zrzuty). Przełącznik ma w UI Automation nazwę równą opisowi pod nim; nagłówek po angielsku: „Online speech recognition” (polskiego nagłówka nie odczytano jako osobnego elementu), opis strony: „Use your voice for apps using Microsoft’s online speech recognition technology.” („Używaj głosu w aplikacjach, korzystając z technologii rozpoznawania mowy online firmy Microsoft.” w polskim Windows).
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: przebieg główny (20:26–20:27) z zapisem `0`: przed zapisem, po zapisie i po cofnięciu; potem dowód odwrotny (20:54–20:55): zapis `HasAccepted` = 1 (z wartościami ubocznymi z tej samej różnicy rejestru, potem cofniętymi) i cofnięcie do `HasAccepted` = 0. Wynik: w przebiegu głównym przełącznik wyłączony we wszystkich fazach (przed = po = cofnięte), bo był wyłączony już na czystej VM; w dowodzie odwrotnym zapis `1` włącza przełącznik i pokazuje sekcję „Start contributing my voice clips”, a powrót do `0` wyłącza go z powrotem. dowód: stan przełącznika w Ustawieniach, treści nie obserwowano.
- **Pro** (`DSO-EN-Pro`), 2026-11-07, przebieg główny 20:26–20:28, dowód odwrotny 20:54–20:55. Ta sama metoda i ten sam wynik.
- Wniosek: `HasAccepted` steruje przełącznikiem w obie strony, a `0` = wyłączony.
- Nie sprawdzono: czy dyktowanie (Win+H) przestaje działać. Okno „Windows Input Experience” otworzyło się tylko w fazie przed zapisem i nie zależało od wartości, która się nie zmieniła. Nie sprawdzono też samych aplikacji korzystających z rozpoznawania mowy online.

## privacy.paint-ai

### Wartości domyślne na świeżym 26H2
Odczyt z VM `DSO-EN-Home` i `DSO-EN-Pro`, 2026-11-07: klucza `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint` i wszystkich trzech wartości **brak**. Paint 11.2601.440.0.

### Obserwacja skutku
- **Home** (`DSO-EN-Home`), 2026-11-07. Metoda: zapis trzech wartości przez API rejestru; Paint 11.2601.440.0 uruchamiany od nowa przed zapisem, po zapisie i po cofnięciu (20:49–20:50) i zamykany po odczycie. Wynik: **nieobserwowalne**. W każdej fazie Paint pokazuje „Download updates to use AI features – You need the latest updates to use new AI features.”, a przycisk „Copilot” jest przed zapisem, po zapisie i po cofnięciu. Jedyna różnica: przycisk „Sign in” znika po zapisie i wraca po cofnięciu, co nie dowodzi wyłączenia funkcji AI. Paint uruchomił się i działał po 10 s w każdej fazie.
- **Pro** (`DSO-EN-Pro`), 2026-11-07. Ta sama metoda i ten sam wynik.
