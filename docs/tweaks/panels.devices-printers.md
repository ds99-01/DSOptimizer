# panels.devices-printers – Urządzenia i drukarki

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Urządzenia i drukarki — Eksplorator plików”, a nie Ustawienia. Zastrzeżenie: wymaga działającego Eksploratora tego samego konta w bieżącej sesji; bez niego odmawia, zamiast zostawić Eksplorator z uprawnieniami administratora.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}`, `arguments` = puste.
Launcher uruchamia przez CreateProcess `%SystemRoot%\explorer.exe` (stała ścieżka z `Environment.GetFolderPath(Windows)`, nie System32) z argumentem `shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}`, bez ShellExecute i bez czekania na okno. Przed startem sprawdza, że w bieżącej sesji działa `explorer.exe` tego samego konta (strażnik powłoki); inaczej `Failed` „Brak Eksploratora tego konta w bieżącej sesji – nie uruchamiam podniesionego Eksploratora.” i nic nie startuje.

Odrzucone warianty:
- `Start-Process 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}'` (WinUtil, ShellExecute): w sesji bez pulpitu użytkownika (konto Administrator) blokuje ok. 108 s i zwraca błąd „Wykonanie serwera nie powiodło się”, a w sesji zalogowanego użytkownika zwraca błąd po 49 ms mimo otwartego okna – fałszywie negatywny wynik. ShellExecute nie istnieje w launcherze.
- `control.exe /name Microsoft.DevicesAndPrinters` (nazwa kanoniczna MS): przekierowuje do aplikacji Ustawienia (`SystemSettings.exe` + `ApplicationFrameHost.exe`), nie do klasycznego okna; fallback `ms-settings:` odrzucony.

## Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelPrinter = „Printer Panel”, `InvokeScript`: `Start-Process 'shell:::{A8A91A66-3A7D-4424-8D24-04E180695C7A}'`. Wskazówka co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names – MS „Canonical Names of Control Panel Items”: `Microsoft.DevicesAndPrinters` = `{A8A91A66-3A7D-4424-8D24-04E180695C7A}` („Devices and Printers”).
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19 (CreateProcess `C:\Windows\explorer.exe shell:::{A8A91A66-…}` w sesji zalogowanego użytkownika): uruchomiony `explorer.exe` kończy się kodem 1 przed 3 s, a okno „Urządzenia i drukarki — Eksplorator plików” (`CabinetWClass`) należy do nowego procesu `explorer.exe /factory,{75dff2b7-…} -Embedding` konta użytkownika.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to tylko proces okna (odczyt VM, 2026-10-19, wyżej).

## Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; program nie sprawdza, czy okno się pokazało.

## Ryzyka i ostrzeżenia
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „Wymaga Eksploratora zalogowanego konta – gdy DSOptimizer działa na innym koncie administratora, kończy się błędem.”
- `risk=safe`: pozycja niczego nie zmienia w systemie; okno zamykasz sam (DSOptimizer nie czeka na nie i go nie zamyka).
- Panel startuje przez `%SystemRoot%\explorer.exe` i wymaga uruchomionego Eksploratora tego samego konta w bieżącej sesji. Bez niego (np. aplikacja podniesiona innym kontem administratora niż zalogowany użytkownik) pozycja kończy się błędem i niczego nie uruchamia: podniesiony Eksplorator zostałby osobnym procesem (zmierzone w VM).
- Okno sprawdzono na polskim i angielskim Windows; przy innych ustawieniach regionalnych tytuł może się różnić.
- Za działający Eksplorator liczy się tylko powłoka konta (`explorer.exe` bez `/factory`); same procesy `/factory` się nie liczą, bo przeżywają śmierć powłoki. Strażnik nie sprawdza tokena znalezionej powłoki (świadome ograniczenie).
- Nie sprawdzono na VM, jak ten panel działa, gdy DSOptimizer jest uruchomiony z innego konta administratora niż konto zalogowanego użytkownika (`control.exe` i `explorer.exe` same używają asocjacji i COM w procesie z uprawnieniami administratora; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro:
- Test automatyczny `panels-devices-printers-no-shell`, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. W sesji bez Eksploratora tego konta program zwrócił oczekiwany `Failed` i nie uruchomił `explorer.exe` z tym panelem. Ten test nie jest `Skip`, ale sprawdza wyłącznie odmowę, nie okno.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Urządzenia i drukarki — Eksplorator plików”, tak samo na Home i Pro.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): `shell:::{A8A91A66-…}` otwiera klasyczne okno „Urządzenia i drukarki”. Z Win+R polecenie idzie przez powłokę, a w programie przez `explorer.exe`, więc ta próba potwierdza panel, a nie polecenie programu.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „Devices and Printers - File Explorer” (`explorer.exe`).

Automatyczny test potwierdził odmowę bez Eksploratora, a osobny pomiar i kliknięcie w programie, że w sesji zalogowanego użytkownika okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
