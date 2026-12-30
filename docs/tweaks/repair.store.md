# repair.store – Napraw Microsoft Store na tym koncie

Dawne id `tools.store-repair` i alias `tool_msstore` z poprzedniej wersji nadal działają.

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie (kategoria „Naprawy”). Akcja ponownie rejestruje z manifestu pakiet `Microsoft.WindowsStore`, który jest już na dysku, dla konta uruchamiającego DSOptimizer (mechanizm z dokumentacji MS), i uznaje sukces dopiero po odczycie zwrotnym. Nie instaluje Microsoft Store i nie obiecuje go na LTSC. Poprzednia wersja używała `wsreset.exe -i`, które zawodziło (zmierzone: kod wyjścia 0 przy błędzie).

## Co zmienia
Zmienia rejestrację pakietu aplikacji `Microsoft.WindowsStore` dla jednego konta (tego, które uruchomiło DSOptimizer). Pliki pakietu w `C:\Program Files\WindowsApps\…` zostają bez zmian; nic nie jest pobierane. Przebieg:
1. Gdy program działa na innym koncie niż zalogowany użytkownik: `Failed` „Naprawa Microsoft Store działa tylko dla konta, na którym działa DSOptimizer: uruchom DSOptimizer na koncie <nazwa>. Nic nie zmieniono.” Powód zmierzony: rejestracja z konta `Administrator` dopisuje pakiet Administratorowi, a wpis zalogowanego użytkownika zostaje bez zmian. Gdy program nie potrafi ustalić zalogowanego użytkownika, akcja odmawia i radzi uruchomić DSOptimizer ponownie w jego sesji, a przy braku paska zadań najpierw `explorer.exe` z Menedżera zadań.
2. `Get-AppxPackage -AllUsers -Name 'Microsoft.WindowsStore'` (dokładna nazwa, bo wzorzec `*Store*` łapie także `Microsoft.StorePurchaseApp`; bez `-AllUsers` pole `PackageUserInformation` jest puste – zmierzone).
3. `Add-AppxPackage -Path "<InstallLocation>\AppxManifest.xml" -Register -DisableDevelopmentMode` (przykład 3 z dokumentacji MS). Błąd polecenia: `Failed` z jego komunikatem.
4. Odczyt zwrotny: pakiet dla konta w stanie `Installed` i `Status` = `Ok` → `Executed` z wersją i pełną nazwą pakietu; inaczej `Failed`.

### Pakiet na dysku, ale niezarejestrowany dla konta
Co robi w zależności od stanu pakietu:
- Konto ma wpis `Installed`: ponowna rejestracja, nawet gdy na dysku są też inne wersje pakietu.
- Pakiet jest na dysku, ale konto nie ma wpisu `Installed` (np. `Staged` dla `S-1-5-18` albo wpis tylko innego konta): rejestracja i odczyt zwrotny.
- Pakietu nie ma na dysku (np. LTSC): `Failed` „Pakiet Microsoft Store nie jest zainstalowany dla tego konta; ta akcja go nie instaluje.”, bez rejestracji i pobierania.
- Kilka pakietów (nie wiadomo, który zarejestrować), brak lokalizacji instalacji albo nieczytelny `AppxManifest.xml`: `Failed` bez rejestracji.

Skrypt nigdy nie woła `wsreset.exe` ani `Remove-AppxPackage`.

## Źródła
- MS: `Add-AppxPackage` (ms.date 2023-05-15), dostęp 2026-10-19: https://learn.microsoft.com/en-us/powershell/module/appx/add-appxpackage – przykład 3 „Add a disabled app package in development mode” (`Get-AppxPackage … InstallLocation`, `Add-AppxPackage -Path $ManifestPath -Register -DisableDevelopmentMode`); `-DisableDevelopmentMode` rejestruje „an existing app package installation that has been disabled, didn't register, or has become corrupted”.
- MS: `Get-AppxPackage` (ms.date 2023-05-15), dostęp 2026-10-19: https://learn.microsoft.com/en-us/powershell/module/appx/get-appxpackage – parametr `-AllUsers`.
- MS: „What's new in Windows 11 Enterprise LTSC 2024” (ms.date 2026-07-15), dostęp 2026-10-19: https://learn.microsoft.com/en-us/windows/whats-new/ltsc/whats-new-windows-11-2024 – „Support for LTSC by apps and tools, such as in-box apps and Microsoft Store, that are designed for the general availability channel release of Windows might be limited.” (jedyny dosłowny cytat MS o Store na LTSC; mówi „wsparcie może być ograniczone”, nie „sklepu nie ma”).
- Pomiar VM 26H2 Home i Pro (build 26300.9457), 2026-10-22: stan `Staged`, rejestracja z manifestu, odczyt zwrotny.
- Odczyt VM 26H2 Home i Pro (build 26300.9457), 2026-10-19:
  - Rejestracja z konta `Administrator`, poza sesją użytkownika: przed nią 0 pakietów dla tego konta; kończy się bez błędu w ok. 2 s i dopisuje Store kontu Administrator, wpis zalogowanego użytkownika bez zmian.
  - Rejestracja w sesji zalogowanego użytkownika: `Ok` w ok. 2 s, `Status` po = `Ok`; zmiany nie widać, bo pakiet był już zarejestrowany.
  - `wsreset.exe -i`: kod wyjścia 0 przy błędzie 0x80070520 (konto Administrator poza sesją użytkownika) i 0x80072ee7 (sesja użytkownika), więc kod 0 nie dowodzi powodzenia; akcja go nie używa.

## Wartości domyślne na świeżym 26H2
Pakiet `Microsoft.WindowsStore` 22506.1400.2.0, `Status` = `Ok`, `Installed` dla konta użytkownika, `InstallLocation` = `C:\Program Files\WindowsApps\Microsoft.WindowsStore_22506.1400.2.0_x64__8wekyb3d8bbwe` na VM 26H2 Home i Pro (odczyt `Get-AppxPackage -AllUsers` z 2026-10-19). Konto `Administrator` nie miało Store do czasu rejestracji z jego sesji.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. Rejestracja pakietu nie ma operacji odwrotnej, dlatego `risk=caution`, a ostrzeżenie w katalogu mówi o skutku nieudanej próby. Dowodem skutku jest odczyt zwrotny w skrypcie (pakiet dla konta w stanie `Installed`, `Status` = `Ok`); kod wyjścia 0 bez niego nie jest możliwy.

## Ryzyka i ostrzeżenia
- `risk=caution`: zmienia rejestrację pakietu systemowego; nieudana próba może zostawić Microsoft Store niezarejestrowany dla konta; brak cofnięcia.
- Akcja nie instaluje Microsoft Store. Na LTSC Microsoft pisze, że wsparcie dla aplikacji wbudowanych i Microsoft Store „might be limited” (cytat wyżej); gdy pakietu nie ma, akcja kończy się błędem, bez nieoficjalnych skryptów instalujących Store.
- Sprawdzenie, czy Store się uruchamia i loguje po rejestracji, wymaga sieci; akcja potwierdza tylko stan pakietu (`Status` = `Ok`), nie działanie sklepu.
- Działa tylko dla konta, które uruchomiło DSOptimizer. Przy „uruchom jako inny administrator” (konto admina ≠ zalogowany użytkownik) akcja odmawia i niczego nie zmienia, bo rejestracja trafiłaby do niewłaściwego konta.
- Sklep w użyciu (VM Home i Pro, 2026-10-22): tuż po zalogowaniu `Add-AppxPackage -Register` zwraca `0x80073D02` („aplikacje trzeba zamknąć: Microsoft.WindowsStore”), choć nie widać procesu z pakietu Sklepu; ta sama rejestracja ok. 76–80 s po starcie `explorer.exe` przechodzi. Akcja kończy się wtedy błędem z komunikatem „Microsoft Store jest teraz w użyciu … zamknij Sklep, odczekaj minutę i uruchom naprawę ponownie” (szczegóły oryginalnego błędu w tym samym komunikacie). Program nie zamyka Sklepu sam (bez `-ForceApplicationShutdown`).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro, bez sieci: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Szczegóły z 2026-10-22, Home i Pro:
- `repair-store-other-account` (program na innym koncie administratora): odmowa, lista pakietów bez zmian.
- `repair-store-register-dso` (pakiet `Installed` dla zalogowanego użytkownika): `Executed`, „zarejestrowany ponownie”.
- `repair-store-staged-dso` (pakiet na dysku bez wpisu konta): `Executed`, a niezależny odczyt po naprawie pokazał `Installed` i `Status` = `Ok`.
- W pierwszym przebiegu `repair-store-register-dso` nie przeszedł na obu VM z powodu `0x80073D02` (Sklep „w użyciu” tuż po zalogowaniu, patrz „Ryzyka i ostrzeżenia”). Od tego czasu test czeka 120 s od startu `explorer.exe`.
- Kliknięcie w programie, 2026-12-30 (Pro, angielski Windows, build 26300.10251; mysz sterowana skryptem, sesja zalogowanego użytkownika), bez sieci: po potwierdzeniu akcja zakończyła się powodzeniem, pakiet w wersji 22611.1401.10.0 ma stan `Ok`. Samego Sklepu nie uruchamiano.
- **Nie sprawdzono:** działania Store po naprawie (VM bez sieci), komputera bez pakietu Store, np. LTSC (tylko testy jednostkowe, bez prawdziwego polecenia), oraz kliknięcia tej pozycji w programie na Home i na polskim Windows (testy automatyczne uruchamiały ją z wiersza poleceń).

## Obserwacja skutku
Metoda (2026-10-22, 3 przebiegi na Home i Pro, build 26300.9457): na koncie zalogowanego użytkownika, z uprawnieniami administratora, `Remove-AppxPackage -Package <PackageFullName Sklepu>`, odczyt `Get-AppxPackage -AllUsers`, `Add-AppxPackage -Register <InstallLocation>\AppxManifest.xml -DisableDevelopmentMode`, odczyt ponowny.
- Przed rejestracją: `Get-AppxPackage -AllUsers` pokazuje dla Sklepu tylko `S-1-5-18` = `Staged`, bez wpisu konta użytkownika.
- Po rejestracji: `Installed` dla konta użytkownika, `Status` = `Ok`; okno „Microsoft Store” otwiera się (strona offline).
- Bez rejestracji (i bez sieci): start Sklepu w stanie `Staged` nie otwiera okna (Home: brak okna w 71 s; Pro: w pierwszym przebiegu otwiera się Eksplorator „Dokumenty”, w powtórce nic).
