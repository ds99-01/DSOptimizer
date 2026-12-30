# Zapisy z testów: pozycje `panels.*`

Pełne zapisy z testów na VM z 2026-10-19 i 2026-11-05 (Windows 11 26H2, build 26300.9457). Fragmenty są wycięte dosłownie z opisów pozycji
`docs/tweaks/panels.*.md` 2026-12-30, gdy opisy skrócono. Każda sekcja to jedna pozycja, a śródtytuły to sekcje opisu, z których pochodzi tekst.
Aktualny opis pozycji jest w jej pliku w `docs/tweaks`; tutaj są zdania w brzmieniu sprzed skrócenia.

## panels.computer-management

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelComputer = „Computer Management”, `InvokeScript`: `compmgmt.msc`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Zarządzanie komputerem” (`MMCMainFrame`) w `mmc.exe` użytkownika (podniesionym). Zmierzona linia poleceń: `"C:\Windows\system32\mmc.exe" "C:\Windows\System32\compmgmt.msc"`.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `mmc.exe` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Zarządzanie komputerem” (`MMCMainFrame`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-computer-management`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-computer-management` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `mmc.exe` z linią poleceń zawierającą `compmgmt.msc`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Zarządzanie komputerem” (`MMCMainFrame`). Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `compmgmt.msc` otwiera klasyczne okno.
- Kliknięte polecenie (`compmgmt.msc`) jest uruchamiane przez `launch` pozycji jako `mmc.exe` z pełną ścieżką pliku `.msc`, więc to nie jest dokładnie to samo polecenie: klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.control-panel

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelControl = „Control Panel”, `InvokeScript`: `control`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Panel sterowania” (`CabinetWClass`) w `explorer.exe` użytkownika (`/factory`).
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `control.exe` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Panel sterowania” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-control-panel`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-control-panel` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje goły `control.exe` (linia poleceń kończy się na `control.exe`, bez argumentów); `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Panel sterowania”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `control` otwiera klasyczne okno.
- Kliknięte polecenie (`control`) nie jest dokładnie tym samym co `launch` pozycji (`control.exe`, pełna ścieżka z System32): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.date-time

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `timedate.cpl` (WinUtil): w VM to samo okno; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelTimedate = „Time and Date”, `InvokeScript`: `timedate.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Data i godzina” (`#32770`) w `rundll32.exe` (podniesionym); `control.exe` kończy się kodem 1 mimo otwartego okna.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `rundll32.exe` (`…\timedate.cpl`) (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Data i godzina” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-date-time`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-date-time` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `rundll32.exe` z linią poleceń zawierającą `timedate.cpl`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Data i godzina”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `timedate.cpl` otwiera klasyczne okno.
- Kliknięte polecenie (`timedate.cpl`) nie jest tym samym co `launch` pozycji (`control.exe /name Microsoft.DateAndTime`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.devices-printers

### Werdykt 26H2
Portować jako `kind=panel`, `risk=safe`: w VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Urządzenia i drukarki — Eksplorator plików”, a nie Ustawienia. Wchodzi z zastrzeżeniem: wymaga Eksploratora tego konta w bieżącej sesji (strażnik); poza taką sesją odmawia, zamiast zostawić podniesiony Eksplorator.

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `Start-Process 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}'` (WinUtil, ShellExecute): w konto Administrator przez PowerShell Direct (sesja 0) blokuje ok. 108 s i zwraca błąd „Wykonanie serwera nie powiodło się”, w sesji użytkownika `dso` (zadanie podniesione) zwraca błąd po 49 ms mimo otwartego okna – fałszywie negatywny wynik. ShellExecute nie istnieje w launcherze.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPrinter = „Printer Panel”, `InvokeScript`: `Start-Process 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}'`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Dodatkowy pomiar (CreateProcess `C:\Windows\explorer.exe shell:::{A8A91A66-…}`, sesja użytkownika `dso` (zadanie podniesione)): uruchomiony `explorer.exe` kończy się kodem 1 przed 3 s, a okno „Urządzenia i drukarki — Eksplorator plików” (`CabinetWClass`) należy do nowego procesu `explorer.exe /factory,{75dff2b7-…} -Embedding` konta użytkownika (sesja 1, token `Limited`, `IsUserShell` = false).
  - Konto Administrator przez PowerShell Direct (sesja 0): CreateProcess bez strażnika zostawił żywy, podniesiony `explorer.exe` Administratora (token `Default`, `Elevated` = true) bez okna dla użytkownika. Dlatego strażnik w tej sesji odmawia (brak Eksploratora Administratora w sesji 0), a przypadek VM przez PS Direct nie sprawdza okna.
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Urządzenia i drukarki — Eksplorator plików” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Brak powłoki konta w sesji (explorer.exe bez `/factory`; same procesy `/factory` nie liczą się, bo przeżywają śmierć powłoki): `Failed` bez startu. Strażnik nie sprawdza tokena znalezionej powłoki (świadome ograniczenie). Przypadek VM `panels-devices-printers-no-shell` (PS Direct jako Administrator, sesja 0) właśnie to sprawdza: oczekuje `Failed` z komunikatem „Brak Eksploratora tego konta” i braku nowego explorer.exe z `shell:::{A8A91A66` w linii poleceń; okno sprawdzi smoke z prawdziwym DSOptimizer.exe w sesji dso (nie sprawdzono ręcznie w programie).
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-devices-printers-no-shell`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-devices-printers-no-shell` (`Flow=Execute`, `ExecuteExit=1`, oczekiwany `Failed`, `MessageContains` „Brak Eksploratora tego konta”): **Passed** na Home i Pro. Wynik wykonania: `OperationFailed` / `Failed`, komunikat „Brak Eksploratora tego konta w bieżącej sesji – nie uruchamiam podniesionego Eksploratora.” Strażnik odmawia, bo PS Direct jako Administrator (sesja 0) nie ma powłoki tego konta. `Check` czeka 3 s i wymaga braku `explorer.exe` z `shell:::{A8A91A66` w linii poleceń (nic nie wystartowało); `Cleanup` zamyka tylko taki proces. Przypadek **nie jest `Skip`**, ale też **nie sprawdza okna**: sprawdza wyłącznie odmowę bez powłoki.
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Urządzenia i drukarki — Eksplorator plików” (`CabinetWClass`), należy do procesu `explorer.exe /factory,{…} -Embedding` konta. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `shell:::{A8A91A66-…}` otwiera klasyczne okno „Urządzenia i drukarki”.
- Wariant `control.exe /name Microsoft.DevicesAndPrinters` odrzucony na podstawie pomiaru na VM (sesje: konto Administrator przez PowerShell Direct i sesja użytkownika `dso`, nie klik ręczny): przekierowuje do Ustawień (`SystemSettings.exe`). Wariant `control.exe /name Microsoft.System` dotyczy `panels.system-properties` (pomiar na VM: brak okna), nie tej pozycji.
- Kliknięte `shell:::{A8A91A66-…}` z Win+R idzie przez powłokę, a `launch` pozycji przez CreateProcess `explorer.exe shell:::{GUID}` (za strażnikiem), więc to nie jest ta sama ścieżka: klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.
- Pozytywna ścieżka (okno przy powłoce konta) nie ma przypadku w runnerze (runner jest Administratorem w sesji 0); sprawdza ją dopiero smoke w sesji `dso`.

## panels.firewall

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `firewall.cpl` (WinUtil): w VM to samo okno; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelFirewall = „Windows Defender Firewall”, `InvokeScript`: `firewall.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Zapora Windows Defender” (`CabinetWClass`) w `explorer.exe` użytkownika (`/factory`).
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `control.exe` z linią `/name Microsoft.WindowsFirewall` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Zapora Windows Defender” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-firewall`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-firewall` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `control.exe` z linią poleceń zawierającą `Microsoft.WindowsFirewall`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Zapora Windows Defender”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `firewall.cpl` otwiera klasyczne okno.
- Kliknięte polecenie (`firewall.cpl`) nie jest tym samym co `launch` pozycji (`control.exe /name Microsoft.WindowsFirewall`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.mouse

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `main.cpl` (WinUtil): w VM to samo okno; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelMouse = „Mouse Properties”, `InvokeScript`: `main.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Właściwości: Mysz” (`#32770`) w `rundll32.exe` (podniesionym); `control.exe` kończy się kodem 1 mimo otwartego okna.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `rundll32.exe` (`Shell32.dll,Control_RunDLL …\main.cpl`) (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Właściwości: Mysz” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-mouse`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-mouse` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `rundll32.exe` z linią poleceń zawierającą `main.cpl`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Właściwości: Mysz”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `main.cpl` otwiera klasyczne okno.
- Kliknięte polecenie (`main.cpl`) nie jest tym samym co `launch` pozycji (`control.exe /name Microsoft.Mouse`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.network-connections

### Werdykt 26H2
Portować jako `kind=panel`, `risk=safe` (alias z poprzedniej wersji `tool_network`): w VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Połączenia sieciowe”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `ncpa.cpl` (WinUtil, poprzednia wersja `tool_network`): w VM to samo okno „Połączenia sieciowe”; remis rozstrzygnięty na korzyść formy MS. To inny panel niż „Centrum sieci i udostępniania” (`Microsoft.NetworkAndSharingCenter`).

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelNetwork = „Network Connections”, `InvokeScript`: `ncpa.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Połączenia sieciowe” (`CabinetWClass`) w `explorer.exe` użytkownika (`/factory`, token `Limited`).
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `control.exe` z linią `netconnections` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Połączenia sieciowe” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-network-connections`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-network-connections` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `control.exe` z linią poleceń zawierającą `netconnections`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Połączenia sieciowe”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `ncpa.cpl` oraz `control.exe netconnections` otwierają klasyczne okno.
- Kliknięte polecenia (`ncpa.cpl`, `control.exe netconnections`) są tylko częściowo zgodne z `launch` pozycji (`control.exe netconnections`; sam `ncpa.cpl` to inne polecenie): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.power-options

### Werdykt 26H2
Portować jako `kind=panel`, `risk=safe` (alias z poprzedniej wersji `tool_pow`): w VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Opcje zasilania”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `powercfg.cpl` (WinUtil) i `control.exe powercfg.cpl` (poprzednia wersja): w VM to samo okno „Opcje zasilania”; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPower = „Power Panel”, `InvokeScript`: `powercfg.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Opcje zasilania” (`CabinetWClass`) w `explorer.exe` użytkownika (`/factory`, token `Limited`); `control.exe` kończy się kodem 1 mimo otwartego okna.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `control.exe` z linią `/name Microsoft.PowerOptions` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Opcje zasilania” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Pozycja nie tworzy ani nie zmienia planów zasilania. Opis w poprzedniej wersji (`tool_pow`) obiecywał plan „Ultimate Performance” – ta pozycja tego nie robi (przeniesione z opisu w programie przy porządkowaniu opisów).
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-power-options`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-power-options` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `control.exe` z linią poleceń zawierającą `Microsoft.PowerOptions`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Opcje zasilania” (w `explorer.exe`; `control.exe` kończy się kodem 1, więc Check patrzy na proces z konta Administrator przez PowerShell Direct (sesja 0), nie na okno). Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `powercfg.cpl` oraz `control.exe /name Microsoft.PowerOptions` otwierają klasyczne okno.
- Kliknięte polecenia (`powercfg.cpl`, `control.exe /name Microsoft.PowerOptions`) są tylko częściowo zgodne z `launch` pozycji (`control.exe /name Microsoft.PowerOptions`; sam `powercfg.cpl` to inne polecenie): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.programs-features

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `appwiz.cpl` (WinUtil): w VM to samo okno; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPrograms = „Programs and Features”, `InvokeScript`: `appwiz.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Programy i funkcje” (`CabinetWClass`) w `explorer.exe` użytkownika (`/factory`); nie przekierowuje do Ustawień.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `control.exe` z linią `/name Microsoft.ProgramsAndFeatures` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Programy i funkcje” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-programs-features`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-programs-features` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `control.exe` z linią poleceń zawierającą `Microsoft.ProgramsAndFeatures`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Programy i funkcje”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `appwiz.cpl` otwiera klasyczne okno.
- Kliknięte polecenie (`appwiz.cpl`) nie jest tym samym co `launch` pozycji (`control.exe /name Microsoft.ProgramsAndFeatures`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.region

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `intl.cpl` (WinUtil): w VM to samo okno; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelRegion = „Region”, `InvokeScript`: `intl.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Region” (`#32770`) w `rundll32.exe` (podniesionym); `control.exe` kończy się kodem 1 mimo otwartego okna.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `rundll32.exe` (`…\intl.cpl`) (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Region” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-region`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-region` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `rundll32.exe` z linią poleceń zawierającą `intl.cpl`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Region”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `intl.cpl` otwiera klasyczne okno.
- Kliknięte polecenie (`intl.cpl`) nie jest tym samym co `launch` pozycji (`control.exe /name Microsoft.RegionAndLanguage`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.security-maintenance

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSecurity = „Security and Maintenance”, `InvokeScript`: `wscui.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Dodatkowy pomiar (CreateProcess `control.exe wscui.cpl`): okno „Zabezpieczenia i konserwacja” (`CabinetWClass`) w nowym `explorer.exe /factory` użytkownika; `control.exe` kończy się kodem 1; w koncie Administrator przez PowerShell Direct (sesja 0) żyje `rundll32.exe`.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `rundll32.exe` z linią `Shell32.dll,Control_RunDLL wscui.cpl` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Zabezpieczenia i konserwacja” (`CabinetWClass`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-security-maintenance`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-security-maintenance` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `rundll32.exe` z linią poleceń zawierającą `wscui.cpl`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Zabezpieczenia i konserwacja”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `wscui.cpl` otwiera klasyczne okno.
- Kliknięte polecenie (`wscui.cpl`) nie jest tym samym co `launch` pozycji (`control.exe wscui.cpl`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.sound

### Werdykt 26H2
Portować jako `kind=panel`, `risk=safe`: w VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Dźwięk”, a nie Ustawienia. Okno potwierdzone odczytem VM; ręczne Win+R bez odpowiedzi – do potwierdzenia: smoke z prawdziwym DSOptimizer.exe w sesji dso (nie sprawdzono ręcznie w programie).

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `mmsys.cpl` (WinUtil): w VM to samo okno; remis rozstrzygnięty na korzyść nazwy kanonicznej MS.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSound = „Sound Settings”, `InvokeScript`: `mmsys.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Dźwięk” (`#32770`) w `rundll32.exe` (podniesionym); `control.exe` kończy się kodem 1 mimo otwartego okna. Rozbieżność: przy ręcznym Win+R nie było odpowiedzi – do potwierdzenia: smoke z prawdziwym DSOptimizer.exe w sesji dso (nie sprawdzono ręcznie w programie).
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `rundll32.exe` (`…\mmsys.cpl`) (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Dźwięk” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-sound`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-sound` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `rundll32.exe` z linią poleceń zawierającą `mmsys.cpl`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Dźwięk” (`#32770`, w podniesionym `rundll32.exe`). Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `mmsys.cpl` bez odpowiedzi - pozycję pominięto. Okno „Dźwięk” potwierdza więc tylko odczyt VM w sesji użytkownika `dso` (zadanie podniesione); ręczny klik nie potwierdza ani nie obala tej pozycji. Do potwierdzenia przy pierwszym użyciu z DSOptimizer.
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.system-properties

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `control.exe /name Microsoft.System`: w sesji użytkownika `dso` (zadanie podniesione) powstaje tylko nowy `explorer.exe /factory` bez okna – odrzucony.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSystem = „System Properties”, `InvokeScript`: `sysdm.cpl`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Dodatkowy pomiar (CreateProcess `control.exe sysdm.cpl`, czysty stan): okno „Właściwości systemu” (`#32770`) w procesie `SystemPropertiesComputerName.exe` (sesja użytkownika `dso`). Którą kartę pokazuje, jest wnioskiem z nazwy procesu (domyślna: „Nazwa komputera”); tytuł okna tego nie rozstrzyga, a cytatu MS o tym pliku brak.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `SystemPropertiesComputerName.exe` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Właściwości systemu” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Okno „Właściwości systemu” jest prawdopodobnie jednoinstancyjne (hipoteza): jeśli inne okno tego typu jest już otwarte, kolejne uruchomienie może tylko je aktywować.
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.
- Scenariusz „DSOptimizer podniesiony innym kontem administratora niż zalogowany użytkownik” nie był mierzony na VM dla tego panelu (host `control.exe`/`explorer.exe` sam używa asocjacji i COM w procesie podniesionym; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-system-properties`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-system-properties` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `SystemPropertiesComputerName.exe` (Setup zamyka przed startem wszystkie `SystemProperties*.exe`, żeby stary proces nie zaliczył Check); `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Właściwości systemu”. Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `sysdm.cpl` otwiera klasyczne okno „Właściwości systemu”.
- Kliknięte polecenie (`sysdm.cpl`) nie jest tym samym co `launch` pozycji (`control.exe sysdm.cpl`): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.system-restore

### Co zmienia
Skutek uboczny (zmierzony na koncie Administrator przez PowerShell Direct (sesja 0), Home i Pro): start usługi `wbengine.exe` (Block Level Backup Engine) towarzyszy uruchomieniu `rstrui.exe`. Kreator otwiera się także przy wyłączonej ochronie systemu i braku punktów przywracania.

### Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelRestore = „Windows Restore”, `InvokeScript`: `rstrui.exe`. Hint co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Przywracanie systemu” (`#32770`) w `rstrui.exe` (podniesionym). Kreator otwiera się także przy wyłączonej ochronie systemu: na VM `RestorePointCount` = 0, `SRInitDone` = 1, `RPSessionInterval` = 0 (Home i Pro); zgodne z oględzinami. Skutek uboczny zmierzony na koncie Administrator przez PowerShell Direct (sesja 0): start usługi `wbengine.exe`.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `rstrui.exe` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Przywracanie systemu” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-system-restore`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-system-restore` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: żyje `rstrui.exe`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Przywracanie systemu”; skutek uboczny: start usługi `wbengine.exe` (zostaje do revertu checkpointu). Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `rstrui.exe` otwiera kreator przywracania, mimo wyłączonej ochrony systemu.
- Kliknięte `rstrui.exe` z Win+R nie jest dokładnie tym samym co `launch` pozycji (CreateProcess pełnej ścieżki z System32): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.

## panels.visual-effects

### Werdykt 26H2
Portować jako `kind=panel`, `risk=safe` (alias z poprzedniej wersji `tool_vis`): w VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Opcje wydajności”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

### Co zmienia
Odrzucone warianty (nie osobne pozycje; dane z VM w sekcji „Źródła”):
- `control.exe sysdm.cpl,,3` (poprzednia wersja `tool_vis`): `control.exe` kończy się kodem 1, a okno należy do `SystemPropertiesAdvanced.exe` (tytuł „Właściwości systemu”, `#32770`) – to jest okno „Właściwości systemu”, nie „Opcje wydajności”. Karta Zaawansowane to wniosek z nazwy procesu (MS nazywa `SystemPropertiesAdvanced.exe` „Advanced system properties”). Efekty wizualne są w tym wariancie o jedno kliknięcie dalej, dlatego wariant odpada dla tej pozycji.

### Źródła
- WinUtil: brak wiersza dla tej pozycji (poprzednia wersja, `core_models.py`: `sysdm.cpl,,3`, odrzucone, patrz wyżej).
- Odczyt VM 26H2 (build 26300.9457), Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), 2026-10-19: Okno „Opcje wydajności” z procesu `SystemPropertiesPerformance.exe` (sesja użytkownika, podniesiony). Przełączników efektów automat nie czytał; według oględzin w VM (2026-10-19) w oknie widać „Efekty wizualne”.
  - Konto Administrator przez PowerShell Direct (sesja 0): po 10 s żyje `SystemPropertiesPerformance.exe` (ta sesja nie pokazuje okna użytkownika, tylko start procesu).
  - Sesja użytkownika `dso` (zadanie podniesione): okno „Opcje wydajności” (`#32770`). Home = Pro we wszystkich polach poza PID-ami.

### Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; czy okno się pokazało, ocenia test VM w sesji użytkownika `dso` (zadanie podniesione; smoke z prawdziwym DSOptimizer.exe w sesji dso – nie sprawdzono ręcznie w programie).

### Ryzyka i ostrzeżenia
- Zmierzone na VM z polskimi ustawieniami regionalnymi; tytuł okna może się różnić na innej kulturze.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `panels-visual-effects`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.
Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w każdym z przypadków paneli `CleanupError` puste.
- `panels-visual-effects` (`Flow=Execute`, `Catalog=BuiltIn`, `RestorePoint=skip`): **Passed** na Home i Pro (`ExecuteExit=0`, `Executed`). `Check` odpytuje w pętli: w ciągu 15 s (pętla co 0,5 s) żyje proces `SystemPropertiesPerformance.exe`; `Cleanup` zamyka tylko procesy pasujące do `Check`. **Check dowodzi, że proces z polecenia żyje (konto Administrator przez PowerShell Direct, sesja 0), nie że okno pojawiło się u użytkownika.**
- Pomiar na VM w sesji użytkownika `dso` (zadanie podniesione, token `Limited`): okno „Opcje wydajności” (zakładka „Efekty wizualne”). Home = Pro.
- Klik ręczny (VM Pro, sesja `dso`, Win+R, 2026-10-19): `SystemPropertiesPerformance.exe` otwiera okno z zakładką „Efekty wizualne”. Win+R z samym `sysdm.cpl,,3` daje błąd „nie można odnaleźć pliku” (poprzednia wersja wołała `control.exe sysdm.cpl,,3`, nie samo `sysdm.cpl,,3`).
- Wariant `control.exe sysdm.cpl,,3` odrzucony na podstawie pomiaru na VM (sesje: konto Administrator przez PowerShell Direct i sesja użytkownika `dso`, nie klik ręczny): otwiera Właściwości systemu (`SystemPropertiesAdvanced.exe`), nie efekty wizualne.
- Kliknięte `SystemPropertiesPerformance.exe` z Win+R nie jest dokładnie tym samym co `launch` pozycji (CreateProcess pełnej ścieżki z System32): klik potwierdza panel, a `launch` pozycji potwierdza dopiero pomiar na VM w sesji użytkownika `dso` (zadanie podniesione).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem. Rozbieżność między „proces żyje” (Check) a oknem widocznym dla użytkownika wyjdzie dopiero przy pierwszym użyciu z aplikacji.
