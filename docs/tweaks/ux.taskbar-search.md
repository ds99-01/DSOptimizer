# ux.taskbar-search – Ukryj wyszukiwanie na pasku zadań

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Na Windows 11 26H2 (Home i Pro) jedna wartość rejestru daje widoczny skutek (sekcja „Obserwacja skutku”). Pozycja jest ręczna: `suggested=false`. Dokumentacji Microsoftu dla tej wartości nie znaleziono.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Search`, wartość `SearchboxTaskbarMode`, **DWord**, ustawiana na `0` (`0` ukrywa, `1` ikona, `2` pole, `3` ikona z napisem); `scope=user`, czyli ustawienie zalogowanego użytkownika.
- Program nie zapisuje `SearchboxTaskbarModeCache` ani polityki `ConfigureSearchOnTaskbarMode`.
- Bez pola wyszukiwania na pasku zostaje więcej miejsca na programy.

## Źródła
- Dokumentacji Microsoftu dla tej wartości nie znaleziono; dowodem jest test (sekcja „Obserwacja skutku”).
- https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-csp-search – Microsoft, dostęp 2026-12-30: polityka `ConfigureSearchOnTaskbarMode`. Odrzucona: działa od Pro w górę, blokuje wybór w Ustawieniach i ma inną numerację (`2` ikona z napisem, `3` pole).
- https://support.microsoft.com/en-us/windows/keyboard-shortcuts-in-windows-dcc61a57-8ff0-cffe-9796-cb9706c75eec – Microsoft, dostęp 2026-12-30 (treść z wyników wyszukiwania): skrót Win+S otwiera wyszukiwanie.
- WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/config/tweaks.json, stan z 2026-12-21), Win11Debloat, folder `Regfiles` (https://github.com/Raphire/Win11Debloat, stan z 2026-12-29) i unattend-generator (https://github.com/cschneegans/unattend-generator): ta sama nazwa wartości i typ. Wskazówka, nie dowód skutku.
- Test na Windows 11 Pro 26H2 (build 26300.9457) po angielsku i po polsku, 2026-11-12 i 2026-11-13: wartość zapisana skryptem w działającej sesji, skutek na zrzutach ekranu bez ponownego uruchamiania Eksploratora.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-12-30 na koncie użytym do pomiaru i na nowym koncie ok. 2 minuty po pierwszym zalogowaniu, build 26300.10251, Home (polski) i Pro (angielski), tak samo na obu: `SearchboxTaskbarMode` = **DWORD 2** (pole wyszukiwania), `SearchboxTaskbarModeCache` = **DWORD 1**.

## Detekcja i undo
- Detekcja: `SearchboxTaskbarMode` = DWORD 0 -> `Applied`; brak wartości, inna wartość albo inny typ -> `NotApplied`.
- Undo przywraca stan sprzed pierwszej zmiany z historii zmian programu (brak wartości = usunięcie). Gdy wpisu nie ma, bo ustawienie było już takie wcześniej, program zapisuje wartość domyślną Windows (`original` = `2`) i ostrzega, że stanu sprzed zmiany nie zna.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżeń w katalogu nie ma.
- Nie sprawdzono paska przy bocznej krawędzi ekranu, kilku monitorów ani Windows 11 24H2 i 25H2.

## Test VM
Windows 11 26H2 (build 26300.10251), Home (polski) i Pro (angielski), 2026-12-30: **Passed**. Program zapisał wartość i wykrył `Applied`, a cofnięcie przywróciło stan startowy, celowo inny niż domyślny w Windows. Konto administratora zostało bez zmian. Skutek na ekranie po zastosowaniu przez program był widoczny od razu, po restarcie Eksploratora i po ponownym zalogowaniu, a po cofnięciu widok wrócił. Nie sprawdzono dla tej pozycji, czy po ręcznej zmianie w Windows pojawia się baner o zmienionych ustawieniach; sprawdzono to tylko przy `ux.taskbar-left` na Pro. Wartości w sekcji „Obserwacja skutku” zapisywał i cofał skrypt.

## Obserwacja skutku
- **Home** (polski Windows) i **Pro** (angielski Windows), 2026-12-30, build 26300.10251. Metoda: przyciski paska zadań i ich położenie z drzewa dostępności, zrzuty ekranu.
- Wynik na obu taki sam: pole wyszukiwania znika w ciągu kilku sekund od zapisu, bez ponownego uruchamiania Eksploratora i bez zmiany `SearchboxTaskbarModeCache`. Win+S i pisanie w menu Start nadal wyszukują.
- Ustawienie zostało po restarcie Eksploratora, ponownym zalogowaniu, restarcie komputera i 15 minutach pracy z siecią. Po cofnięciu pole wraca.
