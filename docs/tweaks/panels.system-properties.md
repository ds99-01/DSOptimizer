# panels.system-properties – Właściwości systemu

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Właściwości systemu”, a nie Ustawienia. Karta w oknie to wniosek z nazwy procesu (`SystemPropertiesComputerName.exe`), nie odczyt tytułu karty.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `control.exe`, `arguments` = `sysdm.cpl`.
Launcher uruchamia przez CreateProcess `C:\Windows\System32\control.exe sysdm.cpl` (plik tylko z System32, nigdy z katalogu bieżącego ani `PATH`), poza Job Objectem skryptów i bez czekania na okno.

Odrzucone warianty:
- `sysdm.cpl` przez ShellExecute (WinUtil): w głównym pomiarze bez nowego procesu i okna – nierozstrzygnięte, bo wcześniejszy wariant `control.exe sysdm.cpl,,3` zostawił otwarte `SystemPropertiesAdvanced.exe` (okno jednoinstancyjne – hipoteza, bez bezpośredniego odczytu). Dodatkowy pomiar w czystym stanie potwierdził okno dla `control.exe sysdm.cpl`.
- `control.exe sysdm.cpl,,3`: otwiera `SystemPropertiesAdvanced.exe` (karta Zaawansowane wg nazwy procesu); zbędny wariant.
- `control.exe /name Microsoft.System`: w sesji zalogowanego użytkownika powstaje tylko nowy `explorer.exe /factory` bez okna – odrzucony.

## Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelSystem = „System Properties”, `InvokeScript`: `sysdm.cpl`. Wskazówka co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items – MS „Executing Control Panel Items”: przykład `control.exe sysdm.cpl,,3` (zakładki; numeracja zmieniała się między wersjami).
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19 (CreateProcess `control.exe sysdm.cpl`, czysty stan): okno „Właściwości systemu” (`#32770`) w procesie `SystemPropertiesComputerName.exe`. Którą kartę pokazuje, jest wnioskiem z nazwy procesu (domyślna: „Nazwa komputera”); tytuł okna tego nie rozstrzyga, a cytatu MS o tym pliku brak.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to tylko proces okna (odczyt VM, 2026-10-19, wyżej).

## Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; program nie sprawdza, czy okno się pokazało.

## Ryzyka i ostrzeżenia
- `risk=safe`: pozycja niczego nie zmienia w systemie; okno zamykasz sam (DSOptimizer nie czeka na nie i go nie zamyka).
- Windows pokazuje naraz tylko jedno z okien „Właściwości systemu” i „Opcje wydajności”. Gdy „Opcje wydajności” są otwarte, program zgłasza wykonanie, a nowe okno się nie pojawia (sprawdzano przez 15 s); po zamknięciu pierwszego okna panel otwiera się normalnie. Tak samo jest bez DSOptimizera. W odwrotnej kolejności też nie pojawia się drugie okno, ale to sprawdzono uruchomieniem wprost, nie z programu. Zmierzone 2026-12-30 na Pro, angielski Windows, build 26300.10251.
- Okno sprawdzono na polskim i angielskim Windows; przy innych ustawieniach regionalnych tytuł może się różnić.
- Nie sprawdzono na VM, jak ten panel działa, gdy DSOptimizer jest uruchomiony z innego konta administratora niż konto zalogowanego użytkownika (`control.exe` i `explorer.exe` same używają asocjacji i COM w procesie z uprawnieniami administratora; DSOptimizer kontroluje tylko ścieżkę uruchamianego pliku).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro:
- Test automatyczny, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Po uruchomieniu pozycji działał `SystemPropertiesComputerName.exe`. To dowód startu procesu, nie okna.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Właściwości systemu”, tak samo na Home i Pro.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): `sysdm.cpl` otwiera klasyczne okno. Program używa innego polecenia (`control.exe sysdm.cpl`), więc ta próba potwierdza panel, a nie polecenie programu.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „System Properties” (`SystemPropertiesComputerName.exe`).

Automatyczny test potwierdził, że program uruchamia właściwe polecenie, a osobny pomiar i kliknięcie w programie, że okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
