# repair.winget – Napraw winget (Instalator aplikacji)

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: bezpieczne (kategoria „Naprawy”). Na świeżej instalacji `winget` bywa niedostępny, bo brakuje aliasu `winget.exe` w profilu konta. Rejestracja istniejącego pakietu „Instalator aplikacji” dla konta przywraca alias bez pobierania czegokolwiek i działa na 26H2 Home i Pro. Bez cofnięcia.

## Co zmienia
Skrypt (`script.apply`), tylko dla konta, które uruchomiło DSOptimizer:
1. Odmowa, gdy SID procesu ≠ SID zalogowanego użytkownika: „Naprawa winget działa tylko dla konta, na którym działa DSOptimizer: uruchom DSOptimizer na koncie <nazwa>.” Nic nie zmieniono. Gdy program nie potrafi ustalić zalogowanego użytkownika, akcja odmawia i radzi uruchomić DSOptimizer ponownie w jego sesji, a przy braku paska zadań najpierw `explorer.exe` z Menedżera zadań.
2. Odczyt: pakiet `Microsoft.DesktopAppInstaller` w stanie `Installed` dla konta (`Get-AppxPackage -AllUsers`, wpis `PackageUserInformation`) oraz `winget --version` z aliasu `%LOCALAPPDATA%\Microsoft\WindowsApps\winget.exe` konta.
3. Oba warunki spełnione (kod 0 i numer wersji `v<cyfry>` w wyjściu) → „winget działa (wersja <v>), nic nie zmieniono.” bez rejestracji.
4. W przeciwnym razie `Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe` (rejestracja pakietu już obecnego w systemie; bez pobierania, bez `-Path`, bez modułów z internetu) i ponowny odczyt według tego samego kryterium.
5. Sukces (`Executed`) tylko po odczycie zwrotnym: „Zarejestrowano ponownie „Instalator aplikacji” dla konta <SID>: winget działa (wersja <v>, odczyt zwrotny).”
6. Gdy po rejestracji dalej nie działa albo brak pakietu: błąd (`Failed`) „Rejestracja nie pomogła: <stan>. Zaktualizuj „Instalator aplikacji” w Microsoft Store: ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1.”

Program nie sprawdza minimalnej wersji: niezmierzona (obraz 26H2 ma jedną wersję, a starszego pakietu nie pobieramy).

## Źródła
- Pomiary na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22.
- Id „Instalatora aplikacji” w Sklepie `9NBLGGH4NNS1`: strona `https://apps.microsoft.com/detail/9NBLGGH4NNS1` („App Installer”) i strona Microsoft „Use WinGet” podają ten sam identyfikator (sprawdzone 2026-10-22).
- Innej dokumentacji MS nie sprawdzono; dowodem jest test na VM opisany niżej.

## Wartości domyślne na świeżym 26H2
Pakiet `Microsoft.DesktopAppInstaller_1.26.509.0_x64__8wekyb3d8bbwe` (w obrazie `…_2025.926.104.0_neutral_~_…`) w stanie `Installed` dla konta, alias `winget.exe` jest (ReparsePoint, długość 0), `winget --version` = `v1.11.510`, kod 0. Na świeżej VM akcja więc kończy się „winget działa …, nic nie zmieniono.”.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. Dowodem skutku jest odczyt zwrotny (`winget --version` kod 0 z wersją i pakiet `Installed` dla konta).

## Ryzyka i ostrzeżenia
- `risk=safe`: rejestracja istniejącego pakietu przywraca alias; gdy winget już działa, nic się nie zmienia.
- Akcja niczego nie pobiera i nie instaluje; bez pakietu w systemie kończy się błędem i odesłaniem do Sklepu.
- Potwierdza tylko uruchomienie `winget --version`; działanie źródeł (`winget search`, `install`) wymaga sieci i nie jest weryfikowane (sam `winget source list` kończy się kodem 0 także offline).
- Tylko konto, na którym działa DSOptimizer; z innego konta administratora odmawia.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Szczegóły z 2026-10-22, Home i Pro:
- Program na innym koncie administratora: odmowa (`Failed`, „… uruchom DSOptimizer na koncie <nazwa>.”), stan pakietu bez zmian.
- Program na koncie zalogowanego użytkownika, po usunięciu aliasu `winget.exe`: `Executed`, „Zarejestrowano ponownie „Instalator aplikacji” … winget działa (wersja v1.11.510, odczyt zwrotny).” Niezależne `winget --version` na tym koncie dało kod 0.
- **Nie sprawdzono:** naprawy, gdy pakiet nie jest zarejestrowany dla konta. Takiego stanu nie da się przygotować (`Remove-AppxPackage` = 0x80073CFA, „part of Windows”), więc test psuje tylko sam alias.

## Obserwacja skutku
Metoda: na koncie zalogowanego użytkownika, z uprawnieniami administratora, usunięcie aliasu `winget.exe`, potem `Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe` i `winget --version`.
- **Home** (build 26300.9457), 2026-10-22: po usunięciu aliasu `winget` = „Nie można odnaleźć określonego pliku”, pakiet dalej `Installed`; rejestracja po nazwie rodziny (0,4–0,5 s) przywraca alias, `winget --version` = `v1.11.510`, kod 0.
- **Pro** (build 26300.9457), 2026-10-22: identycznie (rejestracja 0,53 s). Z siecią: `winget source list` kod 0, `winget search PowerToys` pobrał źródło i zwrócił wynik, kod 0 (akcja tego nie sprawdza).
