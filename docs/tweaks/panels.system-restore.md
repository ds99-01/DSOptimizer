# panels.system-restore – Przywracanie systemu

## Werdykt 26H2
Jest w programie jako panel systemowy, ryzyko: bezpieczne. W VM 26H2 Home i Pro polecenie otwiera klasyczne okno „Przywracanie systemu”, a nie Ustawienia. Pozycja tylko uruchamia program i niczego nie zmienia.

## Co zmienia
Nic: `kind=panel` otwiera okno i nie zapisuje ani rejestru, ani usług, ani plików. Pole `launch`: `file` = `rstrui.exe`, `arguments` = puste.
Launcher uruchamia przez CreateProcess `C:\Windows\System32\rstrui.exe` (plik tylko z System32, nigdy z katalogu bieżącego ani `PATH`), poza Job Objectem skryptów i bez czekania na okno.
Skutek uboczny (zmierzony na VM, Home i Pro): start usługi `wbengine.exe` (Block Level Backup Engine) towarzyszy uruchomieniu `rstrui.exe`. Kreator otwiera się także przy wyłączonej ochronie systemu i braku punktów przywracania.

## Źródła
- WinUtil `config/feature.json` @ `144d516` (MIT, 2026-07-31): WPFPanelRestore = „Windows Restore”, `InvokeScript`: `rstrui.exe`. Wskazówka co do listy i polecenia, nie dowód skutku – https://raw.githubusercontent.com/ChrisTitusTech/winutil/144d51675190ffcb2553b7ba5313f8d602c8ecf9/config/feature.json
- Microsoft Learn: brak strony z nazwą kanoniczną lub poleceniem dla tej pozycji w Windows 11 (nazwę podaje tylko WinUtil); ogólnie MS potwierdza tylko, że Panel sterowania istnieje dla zgodności, a część ustawień migruje do Ustawień: https://support.microsoft.com/en-us/windows/system-configuration-tools-in-windows-f8a49657-b038-43b8-82d3-28bea0c5666b
- Odczyt na VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19: Okno „Przywracanie systemu” (`#32770`) w `rstrui.exe` (podniesionym). Kreator otwiera się także przy wyłączonej ochronie systemu: na VM `RestorePointCount` = 0, `SRInitDone` = 1, `RPSessionInterval` = 0 (Home i Pro); zgodne z oględzinami.

## Wartości domyślne na świeżym 26H2
Nie dotyczy: pozycja nie czyta ani nie zapisuje ustawień. Stan systemu po uruchomieniu to proces okna i usługa `wbengine.exe` (odczyt VM, 2026-10-19, wyżej).

## Detekcja i undo
Nie dotyczy: `kind=panel` nie ma detekcji ani cofnięcia. `Executed` oznacza tylko, że proces wystartował; program nie sprawdza, czy okno się pokazało.

## Ryzyka i ostrzeżenia
- `risk=safe`: pozycja niczego nie zmienia w systemie; okno zamykasz sam (DSOptimizer nie czeka na nie i go nie zamyka).
- Samo uruchomienie kreatora uruchamia też `wbengine.exe` (zmierzone w VM). Kreator może przywrócić system do punktu przywracania – to decyzja użytkownika w otwartym oknie, nie tej pozycji.
- Okno sprawdzono na polskim i angielskim Windows; przy innych ustawieniach regionalnych tytuł może się różnić.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro:
- Test automatyczny, 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Po uruchomieniu pozycji działał `rstrui.exe`. To dowód startu procesu, nie okna.
- Osobny pomiar w sesji zalogowanego użytkownika, 2026-10-19 (polski Windows): polecenie otworzyło okno „Przywracanie systemu”, tak samo na Home i Pro. Po starcie kreatora usługa `wbengine.exe` zostaje uruchomiona aż do przywrócenia VM.
- Ręczna próba przez Win+R, 2026-10-19 (Pro): `rstrui.exe` otwiera kreator przywracania mimo wyłączonej ochrony systemu. Program uruchamia ten plik pełną ścieżką z System32, więc ta próba potwierdza panel, a nie dokładnie polecenie programu.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): otworzyło się okno „System Restore” (`rstrui.exe`).

Automatyczny test potwierdził, że program uruchamia właściwe polecenie, a osobny pomiar i kliknięcie w programie, że okno się otwiera. Nie sprawdzono kliknięcia tej pozycji w programie na Home ani na polskim Windows.
