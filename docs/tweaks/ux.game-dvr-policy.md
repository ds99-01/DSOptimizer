# ux.game-dvr-policy – Zablokuj nagrywanie i transmisję gier na całym komputerze

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie, z dwiema uwagami. Mechanizm jest udokumentowany przez MS (Policy CSP / ADMX), ale dokumentacja mówi o egzekwowaniu na Windows 10 i nie wymienia edycji Home, więc skuteczność na 26H2 jest niepotwierdzona.

## Co zmienia
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR`, wartość `AllowGameDVR`, **DWord**, ustawiana na `0` (Not allowed); `scope=machine`. Microsoft nazywa te zasady „Windows Game Recording and Broadcasting”.
- Na świeżym 26H2 nie istnieje ani wartość, ani klucz `GameDVR`. Apply tworzy klucz; undo usuwa wartość **i** pusty klucz `GameDVR` utworzony przez apply (mechanizm silnika dla `registry[]`), a klucz nadrzędny `...\Policies\Microsoft\Windows` zostaje.

**Zmiana względem poprzedniej wersji:** `ux_gamedvr` było przełącznikiem użytkownika (klucze HKCU). Teraz ta nazwa wskazuje na tę pozycję, czyli politykę maszynową dla wszystkich użytkowników. Odpowiednika użytkownika (`GameDVR_Enabled`) w programie nie ma (patrz `ux.game-dvr.md`: brak źródła MS).

## Źródła
- https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-applicationmanagement – MS, dostęp 2026-10-17 (strona z updated_at 2026-02-28), sekcja AllowGameDVR: typ `int`, 0 = Not allowed, 1 = Allowed (domyślnie); mapowanie GP: `Software\Policies\Microsoft\Windows\GameDVR`, wartość `AllowGameDVR`, plik GameDVR.admx; edycje: Pro, Enterprise, Education, IoT Enterprise (Home niewymieniony); uwaga MS „The policy is only enforced in Windows 10 for desktop”.
- Odczyt VM 26H2 Home i Pro, 2026-10-18 (stan domyślny: brak klucza i wartości).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18:
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\GameDVR\AllowGameDVR`: **brak** – nie istnieje nawet klucz `GameDVR` (Home i Pro). Brak wartości = „nie skonfigurowano” = dozwolone (CSP: wartość domyślna 1).

## Detekcja i undo
- Detekcja: `AllowGameDVR` = 0 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`. Z braku klucza nie wnioskujemy „wyłączone”.
- Undo: przywraca poprzednią wartość, a gdy jej nie było, usuwa ją (`original` = `<RemoveEntry>`) i pusty klucz `GameDVR` utworzony przez apply.

## Ryzyka i ostrzeżenia
- `risk=caution`: polityka maszynowa, dotyczy wszystkich użytkowników, wymaga admina.
- Bez ostrzeżeń w katalogu. Uwagi w katalogu: „W Windows 11 i w edycji Home blokada może nie działać.” oraz „W Ustawieniach może pojawić się komunikat, że niektórymi ustawieniami zarządza organizacja.” Że skutku nie potwierdzono, mówi opis pozycji.
- **Nie testowano**, czy polityka jest egzekwowana na 26H2 Home/Pro; test VM sprawdza zapis, detekcję i czysty undo, nie zmianę zachowania systemu.
- Wyłącza nagrywanie i transmisję; nie usuwa Game Bar.
- Zysku w grach nie mierzono.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, tak samo na Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied` (`AllowGameDVR` = DWORD 0), po cofnięciu `NotApplied`. Cofnięcie usunęło klucz `...\Policies\Microsoft\Windows\GameDVR`, a `...\Policies\Microsoft\Windows` zostawiło.
- Drugi test, z `AllowGameDVR` = 1 ustawionym przed zmianą: cofnięcie przywróciło 1, zamiast usuwać wartość.
- **Nie sprawdzono:** czy polityka jest egzekwowana na 26H2 Home/Pro (Game Bar, nagrywanie, komunikat „zarządzane przez organizację”); test sprawdza tylko zapis, detekcję i czysty undo.
