# tools.restart-explorer – Uruchom ponownie pasek zadań i Eksploratora

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: bezpieczne (alias z poprzedniej wersji `tool_restart_explorer`). Na VM 26H2 Home i Pro po zatrzymaniu powłoki przez `Stop-Process -Force` Windows (winlogon) sam wznawia ją w nie więcej niż 1,42 s, ze zwykłymi uprawnieniami użytkownika (token `Limited`). Poprzednia wersja sama uruchamiała `explorer.exe` i dostawała Eksplorator z uprawnieniami administratora.

## Co zmienia
Nie zapisuje rejestru, usług ani plików. Zatrzymuje powłokę Eksploratora zalogowanego użytkownika w jego sesji i sprawdza, czy wróciła nowa:
1. Odczyt `AutoRestartShell` w `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon` (widok 64-bit). Wartość musi być typu DWORD równego 1; inna albo jej brak = `Failed` („AutoRestartShell = … – winlogon nie wznowi Eksploratora; nic nie zatrzymano”). Akcja nigdy nie zapisuje tej wartości.
2. Wybór procesów `explorer.exe` zalogowanego użytkownika, których linia poleceń nie ma `/factory`. Procesy `explorer.exe /factory,{…} -Embedding` to hosty okien, nie powłoka: ich zatrzymanie nie daje powrotu, więc nigdy nie są zatrzymywane. Brak powłoki albo powłoki w kilku sesjach = `Failed` bez zatrzymania.
3. `Stop-Process -Force` na wszystkich znalezionych powłokach. Zwykle jest jedna; zatrzymanie kilku to zabezpieczenie, a nie zmierzony scenariusz.
4. Czekanie do 10 s na nową powłokę tego samego użytkownika w tej samej sesji. Jest = `Executed`. Nie ma = `Failed` z instrukcją Microsoftu „Menedżer zadań > Uruchom nowe zadanie > explorer.exe” (to krok ręczny, aplikacja niczego nie uruchamia).

Gdy program nie potrafi ustalić zalogowanego użytkownika, akcja odmawia i radzi uruchomić DSOptimizer ponownie w jego sesji, a przy braku paska zadań najpierw `explorer.exe` z Menedżera zadań. Skrypt nigdy sam nie uruchamia `explorer.exe`, bo w poprzedniej wersji właśnie tak powstawał Eksplorator z uprawnieniami administratora. `taskkill` nie jest używany (na powłoce nie był mierzony).

## Źródła
- MS-archiwum (Windows Server 2003 Technical Reference, „AutoRestartShell: Core Services”, ms.date 2009-10-08, `is_archived`), dostęp 2026-10-19: https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-server-2003/cc776814(v=ws.10) – klucz `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon`, `REG_DWORD`, zakres 0 lub 1, domyślnie 1: „Specifies whether the Windows user interface (typically, Explorer.exe) restarts automatically if it stops unexpectedly.”; 0 – użytkownik musi uruchomić interfejs sam (Menedżer zadań > Plik > Uruchom nowe zadanie). Dotyczy Windows Server 2003; dla Windows 11/26H2 nie ma strony MS Learn, więc skutek na 26H2 opiera się na odczycie VM poniżej.
- Odczyt VM 26H2 (build 26300.9457), Home i Pro, 2026-10-19:
  - `AutoRestartShell` = DWORD 1 (Home i Pro); przypadek „brak wartości” nie wystąpił, zachowanie przy braku nie zostało zmierzone (stąd `Failed` zachowawczo).
  - `Stop-Process -Force` na powłoce użytkownika: nowa powłoka po 136–1416 ms (odczyt co 500 ms), ta sama sesja i użytkownik, token `Limited` (niepodniesiony).
  - Obok powłoki działa kilka procesów `C:\Windows\explorer.exe /factory,{5BD95610-9434-43C2-886C-57852CC8A120} -Embedding`. Wybór „najstarszy proces” zawiódł w przebiegu, a zatrzymanie procesu `/factory` nie dało powrotu powłoki – dlatego kryterium to linia poleceń bez `/factory`.
  - Sposób z poprzedniej wersji (`Start-Process C:\Windows\explorer.exe` z procesu administratora): poza sesją użytkownika powstał osobny, podniesiony Eksplorator Administratora; w sesji użytkownika uruchomiony proces kończy się kodem 1 i przekazuje okno do istniejącej powłoki.

## Wartości domyślne na świeżym 26H2
`AutoRestartShell` = 1 (DWORD) w `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon` na VM 26H2 Home i Pro (odczyt 2026-10-19). Powłoka użytkownika: jeden proces `C:\Windows\Explorer.EXE` w sesji użytkownika, obok procesy `/factory`.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia (nic nie jest zapisywane). Dowodem skutku jest nowa powłoka (nowy proces) tego samego konta w tej samej sesji, sprawdzona w skrypcie; sam kod wyjścia 0 bez niej nie jest możliwy.

## Ryzyka i ostrzeżenia
- `risk=safe`: niczego nie zapisuje; skutek uboczny to możliwe zamknięcie okien Eksploratora plików hostowanych w powłoce (operacje kopiowania w nich przerwane; okna `CabinetWClass` bywają w procesach `/factory`, których akcja nie zatrzymuje) oraz zniknięcie paska zadań i pulpitu na kilka sekund (zmierzone do ok. 1,4 s).
- Akcja nie zmienia `AutoRestartShell`; przy wartości 0 albo braku wartości odmawia zatrzymania (pusty pulpit bez automatycznego powrotu byłby gorszy niż brak akcji).
- Wznowiona powłoka ma na VM token `Limited` konta użytkownika, więc pozycja nie wymaga ostrzeżenia o uprawnieniach administratora.
- Ręczne „Zakończ zadanie” w Menedżerze zadań na „Eksplorator Windows” NIE dało powrotu pulpitu (klik ręczny, 2026-10-19, VM Pro). To inny mechanizm niż `Stop-Process -Force` użyty w akcji; przyczyny nie ustalono, więc opis nie obiecuje powrotu po ręcznym zakończeniu z Menedżera. Gdy powłoka nie wraca (także po akcji): Menedżer zadań > Uruchom nowe zadanie > `explorer.exe`.
- Na wolniejszym sprzęcie powrót może trwać dłużej niż limit 10 s: akcja zgłosi wtedy `Failed`, choć powłoka może wrócić chwilę później (komunikat z instrukcją to łagodzi).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-19, Home i Pro: `Executed`, a niezależny odczyt znalazł nowy proces powłoki tego samego użytkownika w tej samej sesji.
- Osobny pomiar w sesji użytkownika, 2026-10-19: po `Stop-Process -Force` nowa powłoka w maks. 1,42 s, token `Limited`.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika): po potwierdzeniu akcja zakończyła się powodzeniem, pasek zadań i pulpit wróciły, a okno programu zostało.
- **Nie sprawdzono** kliknięcia tej pozycji w programie na Home ani na polskim Windows, więc powrotu paska zadań i pulpitu na ekranie też tam nie potwierdzono. Test automatyczny widzi tylko proces powłoki, nie ekran.
