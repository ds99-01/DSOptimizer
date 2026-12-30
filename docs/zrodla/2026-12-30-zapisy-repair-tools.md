# Zapisy z testów: pozycje `repair.*` i `tools.*`

Pełne zapisy z testów na VM od 2026-10-19 do 2026-12-28 (Windows 11 26H2, build 26300.9457; `tools.netfx35` także 26300.10251). Fragmenty są
wycięte dosłownie z opisów pozycji `docs/tweaks/repair.*.md` i `docs/tweaks/tools.*.md` 2026-12-30, gdy opisy skrócono. Każda sekcja to jedna
pozycja, a śródtytuły to sekcje opisu, z których pochodzi tekst. Aktualny opis pozycji jest w jej pliku w `docs/tweaks`; tutaj są zdania
w brzmieniu sprzed skrócenia.

## repair.disk-cleanup

### Werdykt 26H2
Portować jako `kind=action`, `risk=safe` (kategoria „Naprawy”, długa naprawa z oknem postępu). Stały zestaw kroków, mechanizm każdego kroku wybrany pomiarem na VM 26H2 Home i Pro: bezpośrednie usuwanie w C# dla plików, cmdlet dla Optymalizacji dostarczania, DISM dla magazynu składników. **Bez `cleanmgr`** (na VM Home i Pro: „Temporary Files” z PowerShell Direct nie zakończyło się w limicie 1200 s, zwolniło netto ok. 18 MB i usunęło tylko plik sprzed 10 dni, nie ten sprzed 2 dni; bezpośrednie usuwanie w C# usunęło stare pliki). Zysk z Optymalizacji dostarczania na VM mały (pliki pobierane w tej chwili zostają) – duży zysk po zakończonych pobraniach **do potwierdzenia na sprzęcie**.

### Co zmienia
Handler C# `disk-cleanup` (`DiskCleanupHandler`), bez skryptu katalogu:
1. Strażnik `ServicingGuard`: działający proces `dism`, `sfc` albo `cleanmgr` = `Refused` „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.”, nic nie startuje. Potem wolne miejsce dysku systemowego (`IDiskSpace`, `GetDiskFreeSpaceExW`).
2. Krok 1 z 6 „Pliki tymczasowe systemu”: `%SystemRoot%\Temp` – pliki o `LastWriteTimeUtc` starszym niż 24 h (`IRepairFileSystem.DeleteOldFiles`): usuwanie przez uchwyt (`FILE_FLAG_OPEN_REPARSE_POINT`, `share 0` – plik otwarty przez kogokolwiek, także z `FILE_SHARE_DELETE`, zostaje jako „w użyciu”), ścieżka końcowa z uchwytu musi leżeć pod czyszczonym folderem, junction i dowiązanie są usuwane jako sam link (cel nietknięty), podfolder przed wejściem też jest sprawdzany uchwytem (podmieniony na link = nie wchodzimy), puste stare podfoldery znikają, sam folder zostaje. Brak folderu = pominięty.
3. Krok 2 z 6 „Pliki tymczasowe konta”: `<profil>\AppData\Local\Temp` zalogowanego konta tak samo. Profil z wartości `ProfileImagePath` klucza `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\<SID>` (`IRegistry`, zmienne środowiskowe rozwijane). Pominięty z adnotacją, gdy `IUserContext.IsCertain = false` (nie wiadomo, kto jest zalogowany – program nie czyści zamiast niego własnego konta), SID ma zły format, wartości nie ma albo ścieżka nie jest pełną ścieżką lokalną (`X:\…`, bez UNC i `..`).
4. Krok 3 z 6 „Optymalizacja dostarczania”: skrypt `DiskCleanupScripts.DeliveryOptimization` przez `IScriptRunner` (limit `timeoutSeconds`): `Delete-DeliveryOptimizationCache -Force`; brak polecenia (helper `Test-DsoDeliveryOptimizationCmdlet`) = pominięty; błąd cmdletu = błąd kroku z treścią stderr. Wynik ze znacznika w ostatniej linii (`DSO:DO-WYKONANO` / `DSO:DO-BRAK-POLECENIA`), bo cmdlet pisze strumieniem hosta. Bez odczytu zwrotnego rozmiaru pamięci podręcznej – jedynym dowodem jest brak błędu cmdletu, więc linia kroku mówi „wykonano – polecenie zakończyło się bez błędu (pliki pobierane w tej chwili zostają)”, nie „wyczyszczono”. Po limicie skrypt jest przerywany (Job Object skryptów; to nie DISM/SFC/cleanmgr) i krok kończy się błędem – razem z limitem DISM w kroku 5 najgorszy przypadek to ok. 40 min czekania.
5. Krok 4 z 6 „Pobrane aktualizacje”: brak `%SystemRoot%\SoftwareDistribution\Download` = pominięty bez ruszania usług (na świeżej VM katalogu nie ma). Inaczej odczyt `wuauserv` i `bits`, zatrzymanie działających w tej kolejności (`ServiceStopRestore` – logika wydzielona z resetu Windows Update bez zmiany zachowania), `DeleteOldFiles(…\Download, DateTime.MaxValue)` (wszystko, poza plikami w użyciu), przywrócenie usług w odwrotnej kolejności z odczytem stanu. Usługa nie stanęła = krok pominięty, usługi wracają do stanu sprzed. Usługa nie wróciła = błąd kroku i wpis w „nie przywrócono”.
6. Krok 5 z 6 „Magazyn składników”: `%SystemRoot%\System32\dism.exe /Online /Cleanup-Image /StartComponentCleanup` **bez** `/ResetBase` przez `IServicingToolRunner` (`CreateProcessW` pełnej ścieżki, poza Job Objectem, bez zabijania, limit = `timeoutSeconds` = 1200 s), procent z paska DISM do okna postępu („Krok 5 z 6 · Dalej: Miniatury konta”). Kod 0 = wykonano, 3010 (`ERROR_SUCCESS_REBOOT_REQUIRED`) = wykonano z restartem (**niezmierzone**, jak w `repair.system-files`), inny = błąd z kodem i `%SystemRoot%\Logs\DISM\dism.log`. Po limicie: „nadal działa w tle po 20 min – program przestał czekać, a DISM pracuje dalej”, wynik całości `NotConfirmed`. Sukces z kodu wyjścia, **nie** z linii `Number of Reclaimable Packages` w `/AnalyzeComponentStore` – zostaje po czyszczeniu bez `/ResetBase` (na VM po czyszczeniu bez `/ResetBase` linia nadal się pojawia).
7. Krok 6 z 6 „Miniatury konta”: pliki `thumbcache_*.db` bezpośrednio w `<profil>\AppData\Local\Microsoft\Windows\Explorer` (`IRepairFileSystem.DeleteFilesByName`, ten sam mechanizm uchwytu, bez podfolderów, bez `iconcache_*`); zablokowane pomijane i liczone. Warunek konta jak w kroku 2.
8. Wolne miejsce po. Komunikat: „Zwolniono: <DiskSpaceText.Freed>.” (MB albo GB z jednym miejscem, zaokrąglone w dół; spadek wolnego miejsca = „nie da się uczciwie podać zwolnionego miejsca (inne programy zapisywały na dysku)”) i po jednej linii na krok: „wykonano (plików: N, X; młodszych niż 24 h zostało: …; w użyciu zostało: …)”, „pominięto – <powód>”, „błąd – <powód>”.

Wynik: `Executed`, gdy żaden krok nie ma błędu i nic nie zostało w tle; błąd kroku = `Failed` z listą (pozostałe kroki i tak się wykonują: błąd wygrywa też z zatrzymaniem i limitem); DISM po limicie albo „Zatrzymaj” między krokami (pozostałe kroki „pominięto – zatrzymano.”) = `NotConfirmed`. Pominięcia nie psują wyniku.

Nie rusza: Kosza, folderu Pobrane, punktów przywracania, zrzutów pamięci (`*.dmp`, `Minidump`), Windows.old (osobna pozycja) – sprawdza to test `NeverTouchesRecycleBinDownloadsDumps`.

### Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457, pl-PL), 2026-10-22: czyszczenie plików tymczasowych, Optymalizacji dostarczania, pobranych aktualizacji, magazynu składników i miniatur konta; próbka wyjścia `dism-startcomponentcleanup-<ed>.bin` w `tests/DSOptimizer.Tests.Unit/Repair/Samples/`.
- `ProfileList\<SID>\ProfileImagePath`: wartość odczytana na VM (`C:\Users\dso`), brak osobnej strony MS dla tej wartości – dowód: test na VM.

### Wartości domyślne na świeżym 26H2
`SoftwareDistribution\Download` nie istnieje (krok 4 pominięty), pamięć DO bez sieci pusta, miniatury konta `dso`: 15 plików (2 × 1 MB + drobne) – odczyt 2026-10-22. „Cache and Temporary Data” magazynu składników 481 MB (Home) / 404 MB (Pro) odczytano po wcześniejszych przebiegach DISM w tym samym pomiarze, nie na samym checkpoincie (patrz „Obserwacja skutku”).

### Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Odczytem zwrotnym są liczniki usuwania przez uchwyt (usunięte, młode, w użyciu, bajty), znacznik skryptu DO, kod wyjścia DISM, stan usług po przywróceniu i wolne miejsce przed/po. Usuniętych plików nie da się przywrócić (to pliki tymczasowe i pamięci podręczne, które Windows odtwarza).

### Ryzyka i ostrzeżenia
- Znane ograniczenie: między kontrolą uchwytu podfolderu a jego wyliczeniem zostaje wąskie okno; podmiana w tym oknie daje najwyżej zawyżone liczniki, usunięć poza drzewem blokuje kontrola ścieżki końcowej każdego elementu.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `repair-disk-cleanup-admin`, `repair-disk-cleanup`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadki w `tests/vm/cases.psd1`, `Flow='Execute'`, wbudowany katalog, bez sieci:
- `repair-disk-cleanup` (`RunAs='dso'`, CLI z zadania Harmonogramu konta `dso`, więc `IsCertain` = true i SID procesu = zalogowany);
- `repair-disk-cleanup-admin` (bez `RunAs`, CLI jako Administrator PS Direct – kroki konta dotyczą zalogowanego `dso` po SID, nie konta procesu).

`Setup` obu: stare (`LastWriteTime` −2 dni) i świeże pliki oraz stary podfolder ze starym plikiem w `C:\Windows\Temp` i w `%TEMP%` konta `dso`; junction `dso-dc-link` w `%TEMP%` konta `dso` do `C:\dso\guard` z plikiem-strażnikiem (−10 dni), postarzony przez `SetFileTime` na uchwycie z `FILE_FLAG_OPEN_REPARSE_POINT` (świeży link byłby tylko pominięty jako młody); pliki w `SoftwareDistribution\Download` (z podfolderem); `thumbcache_dsotest.db` i `iconcache_dsotest.db` w folderze Explorer konta `dso`; zapis stanu `wuauserv`/`bits`. `Check` (niezależny odczyt w VM): stare pliki i stary podfolder zniknęły, świeże zostały, junction zniknął jako link, strażnik nietknięty, w `Download` brak plików testowych, `thumbcache_dsotest.db` zniknął, `iconcache_dsotest.db` został, usługi działające przed działają, `dism.exe` nie działa. `Expect`: `Executed`, kod 0, `RequiresReboot = $false`, komunikat z linią „Magazyn składników: wykonano (DISM /StartComponentCleanup, kod 0).”. `CliTimeoutSeconds = 2700` (limit DISM i skryptu DO po 1200 s, z zapasem; przebieg trwa poniżej 1 min).

Przebiegi VM (2026-10-23, `tests/vm/Invoke-VmTests.ps1 -CasesPath <tylko te dwa przypadki>`; raporty poza gitem): **Passed** na Home i Pro w obu przebiegach (po 14 zaliczonych / 0 błędów). Czas CLI: `repair-disk-cleanup` (pierwszy, `dso`) 20–54 s (DISM 17 s), `repair-disk-cleanup-admin` (drugi, magazyn już wyczyszczony) 3–9 s. Komunikat (Home i Pro): pliki tymczasowe systemu 2–3 usunięte i 1 młody zostaje, konta 3–5 usuniętych i 1 młody, DO „wykonano”, pobrane aktualizacje 2 pliki, magazyn składników kod 0, miniatury 1–12 usuniętych i 4 w użyciu (trzyma je `explorer.exe` konta `dso`). Pierwsza linia we wszystkich przebiegach: „Zwolniono: nie da się uczciwie podać zwolnionego miejsca (inne programy zapisywały na dysku).” – w log programu (surowe odczyty) wolne miejsce C: spadło w trakcie o 1–120 MB (VM tuż po starcie z checkpointu; pliki testowe mają po kilka KB). Na prawdziwym systemie nie pojawia się zmyślona liczba.

### Obserwacja skutku
Metoda: pomiar mechanizmów (`tests/vm/explore/Invoke-E4B2Exploration.ps1`): przygotowany zestaw plików, wolne miejsce C: przed i po każdym kroku, rozmiary folderów, `/AnalyzeComponentStore` przed i po, próbki procesów.
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: pliki tymczasowe bezpośrednio – stare usunięte, świeży i otwarty bez współdzielenia zostają, junction usunięty jako link, strażnik w celu nietknięty (4a); `Delete-DeliveryOptimizationCache -Force` z pamięcią 5,16 GB / 4 zadania: 0,3 s, folder DO −28,6 MB, zadania w toku zostają (4b); `SoftwareDistribution\Download` 255 MB / 8 plików usunięte przy zatrzymanych `wuauserv` i `bits` (4c); `StartComponentCleanup` kod 0 w 12,1 s, +449 MB („Cache and Temporary Data” 481 MB → 0), `Number of Reclaimable Packages: 2` zostaje (4d); miniatury `dso` 15 plików usunięte przy działającym `explorer.exe` (4e).
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: to samo; DO 5,43 GB / 7 zadań → folder −28,6 MB; `StartComponentCleanup` kod 0 w 11,7 s, +367 MB (404 MB → 0).
- `cleanmgr` „Temporary Files” z PS Direct: usuwa tylko plik sprzed 10 dni, nie kończy się w 20 min (4a, 4f) – nie jest mechanizmem tej pozycji.
- Sam handler (2026-10-23, Home i Pro, przypadki `repair-disk-cleanup` i `repair-disk-cleanup-admin`): `Executed`; niezależny odczyt w VM potwierdza usunięte stare pliki, nietknięte świeże pliki i strażnika za junction, pusty `Download`, usuniętą miniaturę i przywrócone usługi. Na czystym checkpoincie `StartComponentCleanup` nie zwolnił mierzalnego miejsca (wolne C: spadło w trakcie o 1–120 MB). 449/367 MB z pomiaru na VM zmierzono w przebiegu, w którym wcześniej działały `DISM /RestoreHealth` i `/ScanHealth` – prawdopodobnie to one wytworzyły „Cache and Temporary Data” (**niezmierzone**). Ile miejsca zwalnia na używanym komputerze: **do potwierdzenia na sprzęcie**.
- Duży zysk z Optymalizacji dostarczania po zakończonych pobraniach: **do potwierdzenia na sprzęcie** (na VM WU pobierał w trakcie pomiaru).

## repair.dns-flush

### Werdykt 26H2
Portować jako `kind=action`, `risk=safe` (nowa kategoria „Naprawy”): czyszczenie pamięci podręcznej rozwiązywania nazw (`Clear-DnsClientCache`) działa na 26H2 Home i Pro, a skutek da się potwierdzić odczytem zwrotnym (`Get-DnsClientCache`). Bez cofnięcia: pamięć odbudowuje się sama.

### Co zmienia
Czyści pamięć podręczną klienta DNS (usługa `Dnscache`). Nie zmienia ustawień DNS, pliku `hosts`, rejestru ani konfiguracji kart. Skrypt (`script.apply`), po nazwach poleceń (testy jednostkowe, bez prawdziwego polecenia):
3. `Get-DnsClientCache` – odczyt zwrotny.
4. `Get-DsoHostsText` – helper czytający `%SystemRoot%\System32\drivers\etc\hosts` (tylko odczyt; w testach jednostkowych, bez prawdziwego polecenia).

Kryterium sukcesu (decyzja z pomiaru): każdy wpis, który zostaje w pamięci po czyszczeniu, dotyczy nazwy z pliku `hosts` (słowa po adresie, bez komentarzy `#`, bez kropki na końcu, bez rozróżniania wielkości liter) albo jej nazwy odwrotnej (`*.in-addr.arpa`, `*.ip6.arpa`), dowolnego typu i statusu. Pusta pamięć też jest sukcesem. Inny wpis = `Failed` „Pamięć DNS nie została wyczyszczona: zostało N wpisów.” Sukces: „Wyczyszczono pamięć DNS (przed: N wpisów, po: M – tylko wpisy z pliku hosts).”

Nie liczymy spadku liczby wpisów: `Get-DnsClientCache` nie pokazuje nazw publicznych rozwiązanych przez `Resolve-DnsName` ani przez aplikacje (pomiar na Pro z siecią), więc „przed” bywa mniejsze, niż się wydaje, a spadek nie dowodzi niczego.

### Źródła
- Brak dokumentacji MS sprawdzonej w tym zadaniu (strony cmdletów `Clear-DnsClientCache`/`Get-DnsClientCache` nie były pobierane); dowód: test na VM opisany wyżej. Zachowanie „zostają wpisy z `hosts`” pochodzi wyłącznie z pomiaru.

### Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia (nie ma journala). Dowodem skutku jest odczyt zwrotny w skrypcie: kod 0 bez niego nie wystarcza. Pamięć odbuduje się sama przy kolejnych zapytaniach.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `repair-dns-flush`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `repair-dns-flush` (`Flow=Execute`, `Check`: niezależny odczyt `Get-DnsClientCache` i ten sam test „tylko wpisy z `hosts`”): dopisany w `tests/vm/cases.psd1`.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-dns-flush`: **Passed** na Home i Pro – wynik `Executed` „Wyczyszczono pamięć DNS (przed: 2 wpisów, po: 2 – tylko wpisy z pliku hosts)”, `Check` zaliczony. W tym przebiegu `Setup` dopisuje do `hosts` wpis testowy `10.123.45.67 dso-test-hosts.invalid` (jak w pomiarze), bo bez sieci same zapytania `localhost`/`.invalid` dawały „przed: 0 wpisów” (pierwszy przebieg); `Cleanup` usuwa wpis z ponowieniem (na Pro plik `hosts` był chwilowo zajęty). Bez sieci zwykłe odpowiedzi DNS nie trafiają do pamięci, więc VM nie pokazuje usunięcia wpisu spoza `hosts` – to zostaje do obserwacji na sprzęcie.

### Obserwacja skutku
Metoda: odczyt `Get-DnsClientCache` przed i po `Clear-DnsClientCache` (i `ipconfig /flushdns`), po rozwiązaniu nazw (`Resolve-DnsName`) przy podłączonej sieci; zrzut wyjścia w surowych wynikach (poza gitem).
- **Home** (`DSO-26H2-Home`, 26300.9457, bez sieci), 2026-10-22: po czyszczeniu (obie metody) zostają tylko 2 wpisy z `hosts` (A nazwy i PTR). Skutek: pamięć wyczyszczona poza wpisami z `hosts`.
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: bez sieci jak Home (2 wpisy z `hosts`); z siecią (`Default Switch`) 3 wpisy, wszystkie z `hosts`, a `wpad` i wpis negatywny znikają. Nazwy publiczne rozwiązane przez `Resolve-DnsName` (15–19 ms, ponowne zapytanie z pamięci 1 ms) nie były widoczne w `Get-DnsClientCache` ani przed, ani po czyszczeniu – dlatego kryterium nie opiera się na spadku liczby wpisów.

## repair.network-reset

### Co zmienia
Skrypt (`script.apply`), polecenia po nazwie (testy jednostkowe, bez prawdziwych poleceń `netsh`, `Get-NetIPConfiguration`, `Clear-DnsClientCache`):
1. `Get-NetIPConfiguration` – konfiguracja IP każdego adaptera trafia do stdout (a więc do logu): alias, IPv4 z maską, brama, DNS, DHCP tak/nie. Błąd odczytu = `Failed` bez żadnej zmiany.

Błąd po udanym `netsh winsock reset` (kroki 3–4) kończy komunikat zdaniem: „Winsock został już zresetowany – uruchom ponownie komputer; konfiguracja IP sprzed resetu jest w pliku logu.” Przy każdym błędzie akcji skryptowej silnik zapisuje jej stdout w pliku logu (linia „repair.network-reset: wyjście skryptu przed błędem:”), a wynik w oknie niesie tylko stderr – więc kopia konfiguracji IP z kroku 1 jest w logu także przy porażce.

Ostatnia linia stdout: „Polecenia zakończone powodzeniem. Skutek po restarcie komputera. Konfiguracja IP sprzed resetu jest wyżej i w pliku logu.” Skrypt zeruje `$LASTEXITCODE` po przyjęciu kodu 1 z adnotacją, bo opakowanie skryptu kończy się `exit $LASTEXITCODE`.

**Reguła oceny `netsh int ip reset`** (pomiar VM): kod 0 = sukces. Kod 1 **i** dokładnie jedna linia kończąca się na `failed.` **i** w następnej niepustej linii „Odmowa dost…” albo „Access is denied” **i** wszystkie pozostałe pozycje `Resetting …` kończą się `OK!` = sukces z adnotacją „Jedna pozycja chroniona przez system odmówiła dostępu – to zwykłe zachowanie Windows 11, reszta zresetowana.” Każdy inny przypadek (inny kod, więcej niż jedno `failed`, inny komunikat, brak odmowy) = `Failed` z wyjściem. Porównanie bez polskich znaków („Odmowa dost”), bo komunikat przychodzi w złym kodowaniu („dost─Öpu”: bajty UTF-8 czytane jako OEM 852); test pokrywa wariant PL, EN i zniekształcony. Testowy przykład to dosłowne wyjście z VM Home (34 pozycje, 33 `OK!`, jedna `failed.`).

### Źródła
- Test na VM 26H2 Home i Pro (26300.9457), 2026-10-22, konteksty: konto Administrator przez PowerShell Direct (sesja 0) i sesja użytkownika `dso` (zadanie podniesione, Interactive + Highest).
- Odczyt ACL (Home): 6 podkluczy `HKLM\SYSTEM\CurrentControlSet\Control\Nsi` nie otwiera się do zapisu dla Administratora (m.in. `{eb004a00-9b1a-11d4-9123-0050047759bc}\26` i `\4`; SDDL `O:BAG:SYD:P(A;OICI;CCDCLCSWRPRC;;;WD)`) – fabryczny stan świeżego systemu. Którego z nich dotyczy odmowa netsh, nie udało się potwierdzić (`netsh int ip reset <plik>` na 26H2 nie tworzy pliku logu).
- Brak dokumentacji MS sprawdzonej w tym zadaniu (strony poleceń `netsh` nie były pobierane); dowód: test na VM. Wymóg restartu potwierdza komunikat samego narzędzia: „You must restart the computer in order to complete the reset.” Zachowanie na 26H2 pochodzi wyłącznie z pomiaru.

### Wartości domyślne na świeżym 26H2
- Odczyt 2026-10-22, Home i Pro, w obu kontekstach identycznie.

### Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia (nie ma journala). **Odczytu zwrotnego skutku przed restartem nie ma:** do restartu karta nadal ma stary adres, a reset katalogu Winsock i stosu IP działa dopiero po restarcie. Wynik mówi to wprost („Skutek po restarcie komputera”), a silnik przenosi `requiresReboot` do wyniku `Executed` (baner „Wymagany restart”). Konfigurację IP sprzed resetu zapisuje stdout, więc dało się ją odtworzyć ręcznie.

### Ryzyka i ostrzeżenia
- Ostrzeżenia w katalogu (pokazywane też w oknie potwierdzenia; treść oparta na pomiarze): „Ręcznie ustawiony adres IP, maska i brama znikną. Karta sieciowa pobierze adres automatycznie (DHCP).” oraz „VPN i programy sieciowe mogą wymagać ustawienia od nowa.” Uwagi w katalogu: „Obecne ustawienia IP DSOptimizer zapisuje w logu, więc możesz je potem wpisać ręcznie.” oraz „Ręcznie ustawione serwery DNS zostają.”
- Zastrzeżenie pomiaru: karta była rozłączona (netsh zapisał `DisableDhcpOnConnect=1` przy `EnableDHCP=1`); przypadek „karta podłączona, `EnableDHCP=0`” nie został zmierzony.
- Zabronione w tej pozycji (Global Constraints): `netcfg -d`, `ipconfig /release|/renew`, `netsh winhttp reset proxy`.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `repair-network-reset`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `repair-network-reset` (`Flow=Execute`, `Check`: `netsh winsock show catalog` działa; raport ma `requiresReboot=true` dzięki `Expect.RequiresReboot` w runnerze): dopisany w `tests/vm/cases.psd1`.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-network-reset`: **Passed** na Home i Pro – `Executed` z kodem 0, `requiresReboot=true` w raporcie, w komunikacie konfiguracja IP sprzed resetu (APIPA, bez sieci), `netsh winsock reset: kod 0` i `netsh int ip reset: kod 1` z adnotacją; `Check` (`netsh winsock show catalog` działa) zaliczony. VM nie była restartowana po resecie i nie ma sieci ani ręcznego IP na podłączonej karcie – do potwierdzenia na sprzęcie.

### Obserwacja skutku
Metoda: kody wyjścia i pełne wyjście `netsh`, odczyt rejestru `HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{GUID}` (`IPAddress`, `SubnetMask`, `DefaultGateway`, `NameServer`) przed resetem, zaraz po nim i po restarcie VM; ręczny IP ustawiony przez `netsh interface ipv4 set address … source=static` i `Set-DnsClientServerAddress`.
- **Home** (`DSO-26H2-Home`, 26300.9457, bez sieci), 2026-10-22: `winsock reset` kod 0; `int ip reset` kod 1 (jedna odmowa dostępu, reszta OK). Wartości `IPAddress`, `SubnetMask`, `DefaultGateway` znikają z rejestru od razu; ręczny adres działa do restartu, po restarcie karta jest na DHCP (APIPA, bo bez sieci). Ręczne serwery DNS (`NameServer`) przetrwały reset i restart.
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22 (dwa przebiegi: pierwszy ze wszystkimi fazami pomiaru, drugi, powtórka po poprawkach skryptu, bez sieci): identyczny wynik jak Home. Wyniki sieciowe pierwszego przebiegu są nieważne (po resecie karta nie dostała adresu z DHCP); wynik opiera się na powtórce.

## repair.restore-point

### Werdykt 26H2
Portować jako `kind=action`, `risk=safe` (kategoria „Naprawy”): punkt na żądanie przez istniejący `IRestorePointService` (ten sam, który tworzy punkty przed zmianami) działa na 26H2 Home i Pro, gdy ochrona systemu jest włączona. Bez cofnięcia.

### Co zmienia
Handler C# `restore-point` (`RestorePointHandler`), bez skryptu: `IRestorePointService.Create("DSOptimizer – punkt ręczny")`. Serwis na czas wywołania zeruje `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore\SystemRestorePointCreationFrequency` (24-godzinny limit), wywołuje `SystemRestore.CreateRestorePoint`, czeka (do 10 s), aż punkt pojawi się na liście, i przywraca poprzednią wartość limitu. Wyniki:
- `Created` → `Executed`: „Utworzono punkt przywracania „DSOptimizer – punkt ręczny” (<czas lokalny z IClock>).”
- `ProtectionDisabled` → `Failed`: „Ochrona systemu na dysku C: jest wyłączona – włącz ją pozycją „Ochrona systemu” w tej kategorii.” Handler niczego nie włącza po cichu.
- `Failed` → `Failed` z komunikatem serwisu i kodem (`(kod N)`), gdy serwis go podał.

### Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22: punkt utworzony przez `DSOptimizer.exe --apply vmtest.hklm-value --restore-point required` = `Created`; przy wyłączonej ochronie `CreateRestorePoint` zwraca „Nie można uruchomić określonej usługi, ponieważ jest ona wyłączona…”.
- Brak dokumentacji MS sprawdzonej w tym zadaniu; dowód: test na VM opisany niżej.

### Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. Dowodem skutku jest lista punktów (serwis zwraca `Created` dopiero, gdy nowy punkt jest na liście). Utworzony punkt usuwa się ręcznie w oknie „Ochrona systemu” (Konfiguruj → Usuń).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `repair-restore-point-created`, `repair-restore-point-disabled`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadki `repair-restore-point-disabled` (ochrona wyłączona: `Failed` z komunikatem odsyłającym do „Ochrona systemu”) i `repair-restore-point-created` (ochrona włączona w `Setup` przez `Enable-ComputerRestore -Drive 'C:\'`, `Check`: punkt „DSOptimizer – punkt ręczny” na liście) dopisane w `tests/vm/cases.psd1`.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-restore-point-disabled`: **Passed** na Home i Pro (`Failed`, kod 1, „Ochrona systemu na dysku C: jest wyłączona – włącz ją pozycją „Ochrona systemu” w tej kategorii.”, punkt nie powstał). `repair-restore-point-created`: **Passed** na Home i Pro (`Executed`, „Utworzono punkt przywracania „DSOptimizer – punkt ręczny” (…)”, punkt na liście `Get-ComputerRestorePoint`).

### Obserwacja skutku
Metoda: utworzenie punktu przez tę samą usługę (`IRestorePointService`) i odczyt `Get-ComputerRestorePoint` oraz `vssadmin list shadows`; surowe wyniki poza gitem. Akcja ręczna wywołuje tę samą usługę z innym opisem, więc pomiar dotyczy usługi, a nie samego handlera.
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: po włączeniu ochrony punkt powstaje i jest widoczny na liście oraz jako kopia w `vssadmin list shadows`; przy wyłączonej ochronie punktu nie da się utworzyć (WMI zwraca błąd usługi wyłączonej, co usługa mapuje na `ProtectionDisabled`).
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: punkt przez `DSOptimizer.exe --apply vmtest.hklm-value --restore-point required` = `Created` („DSOptimizer – przed vmtest.hklm-value”); zachowanie przy wyłączonej ochronie jak na Home.

## repair.store

Dawniej `tools.store-repair` (kategoria „Narzędzia”); pozycja jest teraz w kategorii „Naprawy” jako `repair.store`, a stare id i alias z poprzedniej wersji `tool_msstore` działają jako aliasy (`--execute tools.store-repair` dalej rozwiązuje się do tej akcji).

### Werdykt 26H2
Portować jako `kind=action`, `risk=caution` (alias z poprzedniej wersji `tool_msstore`), ale w zmienionej, uczciwej formie: akcja ponownie rejestruje z manifestu pakiet `Microsoft.WindowsStore`, który już jest zainstalowany dla konta uruchamiającego DSOptimizer (mechanizm z dokumentacji MS), i uznaje sukces dopiero po odczycie zwrotnym. Nie instaluje Microsoft Store i nie obiecuje „Przywraca Microsoft Store na LTSC” z poprzedniej wersji (`wsreset.exe -i`): to zawodziło (zmierzone: kod wyjścia 0 przy błędzie).

### Co zmienia
Zmienia rejestrację pakietu aplikacji `Microsoft.WindowsStore` dla jednego konta (tego, które uruchomiło DSOptimizer). Pliki pakietu w `C:\Program Files\WindowsApps\…` zostają bez zmian; nic nie jest pobierane. Skrypt (`script.apply`) działa wyłącznie przez trzy helpery zdefiniowane w skrypcie (testy jednostkowe, bez prawdziwego polecenia):
1. `Get-DsoProcessSid` – SID konta bieżącego procesu (`WindowsIdentity.GetCurrent().User`).
2. `Get-DsoStorePackage` – `Get-AppxPackage -AllUsers -Name 'Microsoft.WindowsStore'` (DOKŁADNA nazwa, nie wzorzec `*Store*`, bo ten łapie także `Microsoft.StorePurchaseApp`), z polami `Name`, `PackageFullName`, `Version`, `InstallLocation`, `Status` oraz `Users` (SID i `InstallState` z `PackageUserInformation`). Przełącznik `-AllUsers` jest potrzebny, bo bez niego `PackageUserInformation` jest puste (zmierzone).
3. `Register-DsoStorePackage` – `Add-AppxPackage -Path "<InstallLocation>\AppxManifest.xml" -Register -DisableDevelopmentMode` (przykład 3 z dokumentacji MS).

Czwarty helper, `Get-DsoAccountName` (`SecurityIdentifier.Translate` → nazwa konta, błąd = sam SID; jak w `repair.winget`), służy tylko do komunikatu odmowy (a).

Przebieg i wyniki (żadna ścieżka nie daje sukcesu bez odczytu zwrotnego):
- (a) SID procesu ≠ `$UserSid` (SID zalogowanego użytkownika): `Failed` „Naprawa Microsoft Store działa tylko dla konta, na którym działa DSOptimizer: uruchom DSOptimizer na koncie <nazwa>. Nic nie zmieniono.” (to samo zdanie co w `repair.winget`; nazwa z `Get-DsoAccountName`, a gdy SID-u nie da się przetłumaczyć – sam SID) BEZ odczytu pakietów i wywołania rejestracji. Powód zmierzony: rejestracja z konta `Administrator` dopisuje pakiet Administratorowi, wpis konta `dso` zostaje bez zmian, więc „naprawa” nie dotknęłaby konta, o które chodzi. Gdy program nie potrafi ustalić zalogowanego użytkownika, akcja odmawia i radzi uruchomić DSOptimizer ponownie w jego sesji, a przy braku paska zadań najpierw `explorer.exe` z Menedżera zadań.
- (b) Brak pakietu `Microsoft.WindowsStore` na dysku (nie ma go na liście `-AllUsers`; np. LTSC): `Failed` „Pakiet Microsoft Store nie jest zainstalowany dla tego konta; ta akcja go nie instaluje.”, bez rejestracji. Kilka pakietów o tej nazwie dla konta (albo kilka na dysku bez wpisu `Installed` konta): `Failed` (nie wiadomo, który zarejestrować). Pakiet na dysku bez wpisu `Installed` dla konta (niżej): rejestracja i odczyt zwrotny.
- (c) Brak lokalizacji instalacji albo nieczytelny `AppxManifest.xml`: `Failed` z powodem, bez rejestracji.
- (d) Błąd `Add-AppxPackage`: `Failed` z komunikatem błędu.
- (e) Po rejestracji odczyt zwrotny: brak pakietu dla konta albo `Status` ≠ `Ok`: `Failed`.
- (f) Odczyt zwrotny: pakiet dla konta w stanie `Installed` i `Status` = `Ok`: `Executed` z wersją i pełną nazwą pakietu.

#### Pakiet na dysku, ale niezarejestrowany dla konta
Rozszerzenie mechanizmu o stan, który wcześniej kończył się odmową. Skrypt rozróżnia dwa stany (funkcja `Select-DsoUserStore`):
- `Installed`: pakiet ma wpis konta w stanie `Installed` – dotychczasowe zachowanie (ponowna rejestracja z manifestu). Ten wpis wygrywa, nawet gdy na dysku są też inne wersje pakietu.
- `OnDisk`: pakiet `Microsoft.WindowsStore` jest na dysku (np. `Staged` dla `S-1-5-18`, wpis tylko innego konta, brak wpisów), ale konto nie ma wpisu `Installed` – rejestracja `Add-AppxPackage -Path <InstallLocation>\AppxManifest.xml -Register -DisableDevelopmentMode` i odczyt zwrotny: `Installed` dla SID konta i `Status` = `Ok`. Wiele takich pakietów (niejednoznaczne), brak lokalizacji lub nieczytelny manifest: `Failed` bez rejestracji.
- Brak pakietu na dysku: dotychczasowa odmowa („nie jest zainstalowany dla tego konta; ta akcja go nie instaluje”), bez pobierania.
- Odmowa przy SID procesu ≠ SID zalogowanego użytkownika działa jak dotąd, przed jakąkolwiek zmianą.

**Werdykt: wchodzi** (pomiar VM 26H2 Home i Pro, 2026-10-22, 3 przebiegi; szczegóły w „Obserwacji skutku”).

Skrypt NIGDY nie woła `wsreset.exe` (także `wsreset -i`) ani `Remove-AppxPackage` (bezpieczniki harnessu rzucają przy wywołaniu, którego test nie zastąpił).

### Źródła
  - Pakiet: `Name` = `Microsoft.WindowsStore`, wersja 22506.1400.2.0 (`Microsoft.WindowsStore_22506.1400.2.0_x64__8wekyb3d8bbwe`), `Status` = `Ok`, `InstallLocation` = `C:\Program Files\WindowsApps\Microsoft.WindowsStore_22506.1400.2.0_x64__8wekyb3d8bbwe`, `AppxManifest.xml` istnieje. Filtr `*Store*` łapie też `Microsoft.StorePurchaseApp` (22509.1400.2.0).
  - Konto `Administrator` (PowerShell Direct, sesja 0): przed rejestracją 0 pakietów dla bieżącego konta (pusty wynik bez wyjątku); rejestracja kończy się bez błędu w ok. 2 s i dopisuje Store kontu Administrator, wpis konta `dso` bez zmian.
  - Konto `dso` (sesja użytkownika, zadanie podniesione): rejestracja kończy się `Ok` w ok. 2 s, `Status` po = `Ok`; zmiany nie widać, bo pakiet był już zarejestrowany.
  - `PackageUserInformation` jest puste w odczycie bez `-AllUsers`.
  - `wsreset.exe -i`: kod wyjścia 0 przy błędzie 0x80070520 (konto Administrator przez PowerShell Direct, sesja 0) i 0x80072ee7 (sesja użytkownika `dso`, zadanie podniesione), więc kod 0 nie dowodzi powodzenia; akcja go nie używa.
  - Nietestowane na VM: brak pakietu na dysku (LTSC; pokrywają testy jednostkowe, bez prawdziwego polecenia) i działanie Store po rejestracji (VM bez sieci). `Remove-AppxPackage` jako `dso` zmierzono dopiero 2026-10-22 (przygotowanie stanu `Staged`, sekcja „Obserwacja skutku”).

### Wartości domyślne na świeżym 26H2
Pakiet `Microsoft.WindowsStore` 22506.1400.2.0, `Status` = `Ok`, zainstalowany dla konta `dso` (`Installed`) na VM 26H2 Home i Pro (odczyt `Get-AppxPackage -AllUsers` z 2026-10-19). Konto `Administrator` nie miało Store do czasu rejestracji z jego sesji.

### Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia (nie ma journala). Rejestracja pakietu nie ma operacji odwrotnej, dlatego `risk=caution` i ostrzeżenie „Brak cofnięcia”. Dowodem skutku jest odczyt zwrotny w skrypcie (pakiet dla konta w stanie `Installed`, `Status` = `Ok`); kod wyjścia 0 bez niego nie jest możliwy.

### Ryzyka i ostrzeżenia
- Działa tylko dla konta, które uruchomiło DSOptimizer. Przy „uruchom jako inny administrator” (konto admina ≠ zalogowany użytkownik) akcja odmawia i niczego nie zmienia (uczciwie: rejestracja trafiłaby do niewłaściwego konta).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `repair-store-other-account`, `repair-store-register-dso`, `repair-store-staged-dso`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w przypadkach tej pozycji `CleanupError` puste.
- `repair-store-other-account` (dawniej `tools-store-repair-other-account`) (`Flow=Execute`, `Catalog=BuiltIn`): **Passed** na Home i Pro (`ExecuteExit=1`, `Failed`, komunikat zawierał wtedy „Rejestracja działa tylko dla konta”; po późniejszych poprawkach przypadek sprawdza „uruchom DSOptimizer na koncie”). Runner jest Administratorem, a `$UserSid` to konto `dso`, więc akcja odmawia bez rejestracji. `Setup` zapisuje odczyt `Get-AppxPackage -AllUsers -Name Microsoft.WindowsStore` (rzuca, gdy brak pakietu lub brak linii z `|S-1-5-21-`, co potwierdza kształt `UserSecurityId.Sid`; zapisuje też odczyt manifestu, tylko do odczytu); `Check` wymaga, by odczyt `-AllUsers` po akcji był identyczny jak przed (brak nowego wpisu Administratora); `Cleanup` usuwa pliki pomocnicze.
- `tools-store-repair-register-dso` (przebieg 2026-10-19): **Skipped** (runner nie umiał `RunAs`). Zastąpiony aktywnym `repair-store-register-dso` (`RunAs='dso'`): stan `Installed` bez zmian, akcja rejestruje ponownie i odczyt zwrotny zostaje `Installed` + `Status` = `Ok`.
- `repair-store-staged-dso` (`RunAs='dso'`): `Setup` przygotowuje stan `Staged` jak w pomiarze (`Remove-AppxPackage -Package <PackageFullName>` w procesie `dso` przez zadanie Harmonogramu, Interactive + Highest), `Check`: `InstallState` dla SID `dso` = `Installed`. Działanie Store po naprawie wymaga sieci, której VM nie ma.
- Test na VM w sesji użytkownika `dso` (zadanie podniesione): rejestracja z manifestu kończy się `Ok` w ok. 2 s, `Status` po = `Ok`; konto Administrator przez PowerShell Direct (sesja 0) rejestruje pakiet dla Administratora, a wpis `dso` zostaje bez zmian.
- **Nietestowane na VM:** pozytywna ścieżka z `DSOptimizer.exe` w GUI (sukces rejestracji w sesji konta, które uruchomiło aplikację; CLI jako `dso` pokrywają `repair-store-register-dso` i `repair-store-staged-dso`) i działanie Store po naprawie (brak sieci). Nie ma też instalacji Store (także na LTSC) ani `wsreset -i`.
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie**. Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-store-other-account`, `repair-store-register-dso` i `repair-store-staged-dso`: **Passed** na Home i Pro (odmowa dla innego konta; `Executed` „zarejestrowany ponownie”; w przypadku Staged: `Executed` „był na dysku bez wpisu Installed dla tego konta”, `Check` = `Installed` + `Status Ok` dla SID `dso`). `repair-store-register-dso` w pierwszym przebiegu padał na obu VM z `0x80073D02` (Sklep „w użyciu” tuż po zalogowaniu, patrz „Ryzyka”), więc `Setup` czeka, aż od startu `explorer.exe` konta `dso` minie 120 s.

### Obserwacja skutku
Metoda (2026-10-22, 3 przebiegi na `DSO-26H2-Home` i `DSO-26H2-Pro`, build 26300.9457): w procesie konta `dso` (zadanie Harmonogramu Interactive + Highest, jak DSOptimizer po UAC) `Remove-AppxPackage -Package <PackageFullName Sklepu>` (0,8 s), odczyt `Get-AppxPackage -AllUsers`, `Add-AppxPackage -Register <InstallLocation>\AppxManifest.xml -DisableDevelopmentMode`, odczyt ponowny.
- Przed: `Get-AppxPackage -AllUsers` pokazuje dla `Microsoft.WindowsStore_22506.1400.2.0_x64__8wekyb3d8bbwe` tylko `S-1-5-18` = `Staged`, bez wpisu SID `dso`; `Get-AppxProvisionedPackage -Online` nadal ma Sklep (`Microsoft.WindowsStore_22506.1400.2.0_neutral_~_8wekyb3d8bbwe`).
- Po rejestracji: `InstallState` dla SID `dso` = `Installed`, `Status` = `Ok`; okno „Microsoft Store” otwiera się (strona offline; start przez `explorer.exe shell:AppsFolder\Microsoft.WindowsStore_8wekyb3d8bbwe!App`).
- Bez sieci i bez rejestracji: start Sklepu w stanie `Staged` nie otwiera okna (Home: brak okna w 71 s; Pro: w pierwszym przebiegu otwiera się Eksplorator „Dokumenty”, w powtórce po poprawkach skryptu nic).
- Wniosek: wchodzi. Naprawa musi działać jako zalogowany (SID procesu = SID zalogowanego użytkownika), tak jak dotąd.

## repair.system-files

### Co zmienia
Handler C# `system-files` (`SystemFilesHandler`), bez skryptu:
1. Strażnik `ServicingGuard`: działający proces `dism`, `sfc` albo `cleanmgr` = `Refused` „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.”, nic nie startuje.
2. Krok 1 z 2 „DISM”: `%SystemRoot%\System32\dism.exe /Online /Cleanup-Image /RestoreHealth` przez `IServicingToolRunner` (`ServicingToolRunner`: `CreateProcessW` pełnej ścieżki, poza Job Objectem, bez zabijania, limit czekania = `timeoutSeconds` = 2700 s). Procent z paska (`[====  45.0%  ]`, strona OEM) idzie do okna postępu („Krok 1 z 2 · Dalej: SFC”). Przed startem odczyt długości `%SystemRoot%\Logs\CBS\CBS.log`, po końcu segment od tego offsetu (`ReadSharedFrom`, najwyżej ostatnie 16 MB).
3. Werdykt DISM (`DismOutcome`): kod 0 + blok „Checking System Update Readiness.” z `Total Detected Corruption` = 0 → zdrowy; > 0 i wszystko naprawione → naprawiony; mniej naprawionych → błąd; kod 0 bez bloku → „zdrowy albo naprawiony”. Kod 3010 → restart. `0x800F081F`, `0x800F0906` → „nie znaleziono plików do naprawy – potrzebny internet (Windows Update) albo nośnik instalacyjny”. `0x800F0907` → „zasady tego komputera nie pozwalają pobrać plików do naprawy z Windows Update. Zapytaj administratora”. Inny kod (także `0x800F0950`) → błąd z kodem szesnastkowo i ścieżką `%SystemRoot%\Logs\DISM\dism.log`. Po porażce DISM SFC i tak startuje.
5. Krok 2 z 2 „SFC”: `%SystemRoot%\System32\sfc.exe /scannow` tak samo (wyjście UTF-16LE bez BOM, procent przez samo `\r`). Odczyt klucza `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending` przed i po SFC.
6. Werdykt SFC (`SfcOutcome`) ze znaczników `[SR]` segmentu `CBS.log` z tego przebiegu: `Cannot repair member file` → nie wszystko naprawiono; `Repairing corrupted file … from store` / `Repaired file … by copying from backup` → naprawiono; ślad naprawy (te znaczniki albo `[SR] Repairing N components` z N > 0) razem z kluczem `RebootPending`, którego nie było przed SFC → naprawa po restarcie; `[SR] Verify complete` bez śladu naprawy i kod 0 → brak naruszeń; reszta (brak segmentu, brak `[SR]`, kod ≠ 0) → niejednoznaczne.
7. Wynik zbiorczy: `Executed` tylko, gdy DISM ∈ {zdrowy, naprawiony, zdrowy albo naprawiony, restart} i SFC ∈ {brak naruszeń, naprawiono, naprawa po restarcie}. DISM brak źródła / błąd albo SFC „nie wszystko” → `Failed`. SFC niejednoznaczne → `NotConfirmed` ze ścieżką `CBS.log`. `RequiresReboot` przy DISM 3010 albo SFC „naprawa po restarcie”. Komunikat: linia DISM, linia SFC i „Logi: %SystemRoot%\Logs\DISM\dism.log, %SystemRoot%\Logs\CBS\CBS.log.”.
8. Limit czasu: DISM po 45 min → `NotConfirmed` „DISM nadal działa w tle po 45 min – program przestał czekać. Wynik sprawdzisz w %SystemRoot%\Logs\DISM\dism.log.”, SFC nie startuje (i tak czekałby na koniec DISM – na VM drugi DISM i SFC uruchomione w trakcie `RestoreHealth` czekały do jego końca). SFC po 45 min → `NotConfirmed` „SFC nadal działa w tle po 45 min – …” ze ścieżką `CBS.log`. Narzędzie pracuje dalej, okno postępu przechodzi do wyniku, a kolejna długa naprawa dostaje `Refused`.

Pełne zdania narzędzi (bez linii pasków postępu) trafiają do logu programu, a wszystkie linie do wyjścia akcji.

### Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457, pl-PL), 2026-10-22: DISM i SFC, kody wyjścia, czas, trwająca operacja serwisowania; próbki wyjścia i segmentów `CBS.log` w `tests/DSOptimizer.Tests.Unit/Repair/Samples/`.

### Wartości domyślne na świeżym 26H2
Magazyn składników zdrowy (`Total Detected Corruption: 0`), SFC bez naruszeń, klucz `RebootPending` brak – odczyt 2026-10-22, Home i Pro. Procesy `dism`, `sfc`, `cleanmgr` nie działają na bezczynnej VM (baseline 4 × 36 próbek).

### Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Odczytem zwrotnym skutku są kody wyjścia oraz segmenty `CBS.log` z tego przebiegu (blok podsumowania DISM i znaczniki `[SR]` SFC); bez nich wynik to `NotConfirmed`, nigdy „wykonano”. Naprawy plików systemowych nie da się cofnąć – przywracają stan z magazynu składników.

### Ryzyka i ostrzeżenia
- Znane ograniczenie strażnika: nie wykrywa instalacji aktualizacji przez Windows Update (`TiWorker` wykluczony – fałszywe alarmy); drugie narzędzie serwisowania w takiej sytuacji czeka na koniec pierwszego (na VM drugi DISM i SFC czekały do końca pierwszego), więc naprawa trwa dłużej, ale nie psuje się.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `repair-system-files`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `repair-system-files` w `tests/vm/cases.psd1`: `Flow='Execute'`, wbudowany katalog, `CliTimeoutSeconds = 1200`, `Expect`: `Executed`, kod 0, `RequiresReboot = $false`; `Check`: w `CBS.log` jest segment `[SR]` z tego przebiegu (po znaczniku czasu sprzed startu) i w VM nie działa `dism.exe` ani `sfc.exe`. Przypadek `repair-system-files-repaired` z planu wypadł (bez uszkadzania plików chronionych).

Przebieg VM (2026-10-23, `tests/vm/Invoke-VmTests.ps1 -CasesPath <tylko ten przypadek>`; raporty poza gitem): **Passed** na Home i Pro (po 7 zaliczonych / 0 błędów). Home: `Executed`, kod 0, `requiresReboot=false`, CLI 146,5 s (DISM 87 s, SFC 60 s); Pro: to samo, 149 s (DISM 85 s, SFC 63 s). Komunikat na obu: „DISM: magazyn składników jest zdrowy – nie wykryto uszkodzeń.” / „SFC: nie znaleziono naruszeń integralności plików systemowych.” Przebieg trwa poniżej 30 min, więc przypadek jest w domyślnym przebiegu (bez `Skip`).

Pomiar (2026-10-23, Home i Pro): po limicie czekania CLI kończy się (`NotConfirmed`, kod 4), a DISM i SFC z zamkniętym potokiem pracują dalej i kończą się kodem 0 z pełnym wynikiem w `CBS.log` – z PS Direct i z zadania Harmonogramu konta `dso`.

### Obserwacja skutku
Metoda: uruchomienie obu narzędzi z pełnej ścieżki System32 z przekierowanym wyjściem (jak `ServicingToolRunner`), zapis bajtów wyjścia, segmentów `CBS.log` i `dism.log` od offsetu sprzed startu, próbki procesów co 5 s (`tests/vm/explore/Invoke-E4B2Exploration.ps1`).
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: DISM `/RestoreHealth` bez sieci kod 0 w 74,5 s, `CBS.log`: `Total Detected Corruption: 0`, `Operation result: 0x0`; SFC `/scannow` kod 0 w 52,4 s, „Windows Resource Protection did not find any integrity violations.”, 498 linii `[SR]` bez znaczników naprawy (`Repairing 0 components`). Restart nie jest potrzebny (`RebootPending` brak).
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: DISM kod 0 w 72,1 s, ten sam blok podsumowania; SFC kod 0 w 53,9 s, 525 linii `[SR]`, te same szablony.
- Sam handler (2026-10-23, Home i Pro): `DSOptimizer.exe --execute repair.system-files` = `Executed`, a niezależny odczyt w VM potwierdza blok podsumowania DISM i znaczniki `[SR]` tego przebiegu w `CBS.log` oraz brak działającego `dism.exe`/`sfc.exe` po powrocie CLI (przypadek `repair-system-files`).

## repair.system-protection

### Co zmienia
Skrypt (`script.detect` / `capture` / `apply` / `undo`), po nazwach poleceń (testy jednostkowe, bez prawdziwego polecenia):
- `Enable-ComputerRestore -Drive 'C:\'` (apply) i `Disable-ComputerRestore -Drive 'C:\'` (undo). Limit miejsca ustawia VSS sam (3% woluminu, ta sama wartość co przy włączeniu z okna); **bez `vssadmin resize`**, więc `vssadmin` w ogóle nie jest wołany.
- Odczyt (tylko odczyt, testy jednostkowe, bez prawdziwego polecenia): `Get-DsoSystemVolumeId` (CIM `Win32_Volume`, `DriveLetter='C:'`, `DeviceID` = `\\?\Volume{GUID}\`) i `Get-DsoProtectionClients` (wartość REG_MULTI_SZ `{09F7EDC5-294E-4180-AF6A-FB0E6A0E9513}` w `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SPP\Clients`, widok 64-bit).

### Źródła
- Reguła skojarzenia wpisu z woluminem C: jest odtworzeniem `src/DSOptimizer.Windows/Apps/SystemProtectionReader.cs`: wpis włączony, gdy któryś element wartości zawiera GUID woluminu C: z `Win32_Volume`.
- Brak dokumentacji MS sprawdzonej w tym zadaniu; dowód: test na VM opisany niżej.

### Detekcja i undo
- Apply kończy się sukcesem dopiero po odczycie zwrotnym (wpis C: jest); inaczej błąd „Ochrona systemu nie została włączona…”. Już włączona = `AlreadyApplied` (silnik, przed skryptem).

### Ryzyka i ostrzeżenia
- Pierwsze ostrzeżenie to skrót tekstu poprawionego, bo pomiar przeczy brzmieniu „usuwa wszystkie punkty”. Pełny tekst: „Wyłączenie ochrony systemu blokuje tworzenie nowych punktów przywracania i przywracanie systemu z istniejących. Istniejące punkty zostają na dysku (zajmują miejsce) i wrócą po ponownym włączeniu ochrony; usunąć je można w oknie »Ochrona systemu« (Konfiguruj → Usuń).”

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `repair-system-protection`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `repair-system-protection` (`Flow=Full`, `Snapshot`: wartość `{09F7EDC5-…}` w `SPP\Clients`) dopisany w `tests/vm/cases.psd1`.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-system-protection`: **Passed** na Home i Pro – `NotApplied` → apply `Applied` → detekcja `Applied` → undo `Undone` → `NotApplied`, `CheckAfterApply`/`CheckAfterUndo` (wpis woluminu C: w `SPP\Clients`) zaliczone, stan końcowy wartości `SPP\Clients` = stan przed. Wyścigu zapisu `SPP\Clients` po `Enable-ComputerRestore` (drobne ustalenie) nie zaobserwowano.

### Obserwacja skutku
Metoda: odczyt `SPP\Clients`, `vssadmin list shadowstorage` i `Get-ComputerRestorePoint` przed i po zmianie; punkt tworzony po włączeniu; surowe wyniki poza gitem.
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: włączenie z okna „Ochrona systemu” (`SystemPropertiesProtection.exe` → Konfiguruj → „Włącz ochronę systemu”) i `Enable-ComputerRestore -Drive 'C:\'` (24–26 ms) dają ten sam stan: wpis w `SPP\Clients`, shadow storage powstaje przy pierwszym punkcie z limitem 2 052 367 196 B = 3,0% woluminu 68 412 239 872 B. `Disable-ComputerRestore -Drive 'C:\'` usuwa wpis, ale punkt zostaje (`Get-ComputerRestorePoint` i `vssadmin list shadows` go widzą po 3 s, 60 s i po restarcie VM); po ponownym `Enable-ComputerRestore` punkt jest znów na liście. Przy wyłączonej ochronie punktu nie da się utworzyć (WMI: usługa wyłączona).
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: identycznie jak na Home (w dwóch przebiegach).

## repair.windows-old

### Werdykt 26H2
Portować jako `kind=action`, `risk=caution` (kategoria „Naprawy”, długa naprawa z oknem postępu). Mechanizm
zmierzony na VM 26H2 Home i Pro: program obsługi
„Previous Installations” Oczyszczania dysku (`cleanmgr /sagerun`) rozpoznaje przygotowany folder `C:\Windows.old` i go usuwa.
Tylko mechanizm A – bez przejmowania własności i zmiany ACL w C# (przyjęta decyzja). Przygotowany folder to zwykłe
pliki z właścicielem `BUILTIN\Administratorzy`; prawdziwy `Windows.old` po aktualizacji funkcji ma pliki z ACL `TrustedInstaller` i
tysiące elementów – ten scenariusz jest **do potwierdzenia na sprzęcie**.

### Co zmienia
Handler C# `windows-old` (`WindowsOldHandler`), bez skryptu katalogu:
1. Strażnik `ServicingGuard`: działający proces `dism`, `sfc` albo `cleanmgr` = `Refused` „Poprzednia operacja serwisowania jeszcze
   trwa – spróbuj za chwilę.”, nic nie startuje.
2. Brak `<SystemDrive>\Windows.old` (dysk z `%SystemRoot%`) = `NotSupported` „Nie ma poprzedniej instalacji Windows – nie ma czego
   usuwać.”, bez żadnego kroku (rejestr nawet nieczytany). Istnienie folderu sprawdza `IRepairFileSystem.ProbeDirectory`
   (`File.GetAttributes`), nie `Directory.Exists`: „nie ma” tylko przy `ERROR_FILE_NOT_FOUND`/`ERROR_PATH_NOT_FOUND`, każdy inny błąd
   (brak dostępu, folder w trakcie usuwania, dysk niegotowy) = `Failed` „Nie udało się sprawdzić folderu … – nic nie zmieniono.”
   (wynik jest pewny: niczego nie zmieniono ani nie uruchomiono). Potem wolne miejsce dysku systemowego (`IDiskSpace`).
3. Sprawdzenie ustawień Oczyszczania dysku przed jakimkolwiek zapisem: lista podkluczy
   `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches` (`IRegistry.SubKeyNames`, widok 64-bit) i odczyt wartości
   `StateFlags7351` pod każdym. Istniejąca wartość (cudze `cleanmgr /sageset:7351` albo przerwany wcześniej przebieg), błąd odczytu
   albo brak klucza `VolumeCaches\Previous Installations` = `Failed` „… – nic nie zmieniono.”; niczego nie zapisujemy i nie
   uruchamiamy. Numer `WindowsOldHandler.SageRunId = 7351` z pomiaru na VM (na świeżej 26H2 brak jakiejkolwiek wartości `StateFlags*`
   pod 31 programami obsługi; `cleanmgr` przyjmuje 0–9999).
4. Po potwierdzeniu przebiegu nie da się przerwać: oba zdarzenia postępu mają `ActionProgress.Stoppable = false`, więc
   `ActionRun.CanStop` jest `false` przez cały przebieg i okno nie oferuje „Zatrzymaj” (test `GuiModel_CanStopFalseThroughoutRun`).
   Handler nie czyta tokenu anulowania; token anulowany przed startem obsługuje silnik (`TweakEngine.RunHandler`: „Anulowano przed
   uruchomieniem”), a CLI nie ma zatrzymania. Wycofać się można tylko w oknie potwierdzenia.
5. Krok 1 z 2 „Oczyszczanie dysku”: `StateFlags7351` = DWORD `2` (zaznaczone) **tylko** pod `VolumeCaches\Previous Installations`,
   potem `%SystemRoot%\System32\cleanmgr.exe /sagerun:7351` przez `IServicingToolRunner` (`CreateProcessW` pełnej ścieżki, poza Job
   Objectem, bez zabijania, limit = `timeoutSeconds` = 2700 s). Program czeka na koniec procesu (wniosek z pomiaru: folder znika w kilka
   sekund, ale w pomiarze mechanizmu cleanmgr z `DismHost` pracował jeszcze ok. 11 min; czy usunięcie flagi przed końcem procesu
   zmienia wynik – niezmierzone). W przebiegach handlera cleanmgr kończył się sam po 7 s – sekcja „Obserwacja skutku”. W `finally` usunięcie własnej wartości `StateFlags7351` – także po błędzie startu, wyjątku i limicie. Nieudane
   zaznaczenie = `Failed`, cleanmgr nie startuje. Nieudane usunięcie = `Failed` z wpisem w „nie przywrócono” (inaczej kolejne
   uruchomienie odmówi przez punkt 3).
6. Krok 2 z 2 „Sprawdzenie” (odczyt zwrotny): wolne miejsce po i istnienie folderu.
   - folder nie istnieje = `Executed` „Usunięto poprzednią instalację Windows. Zwolniono: <DiskSpaceText.Freed>.” (kod cleanmgr ≠ 0
     dopisany jako uwaga; kodów cleanmgr MS nie opisuje);
   - błąd sprawdzenia folderu (`ProbeDirectory` rzuca) = `NotConfirmed` „Oczyszczanie dysku zakończyło pracę, ale nie udało się
     sprawdzić, czy folder … zniknął (<błąd>) – sprawdź go ręcznie”; uwaga o kodzie cleanmgr zostaje, a nieusunięta flaga i tak daje
     `Failed` z wpisem w „nie przywrócono”;
   - po limicie = `NotConfirmed` „Czyszczenie nadal działa w tle – program przestał czekać po 45 min.” + stan folderu („jeszcze
     istnieje – sprawdź go później”, „już nie istnieje (zwolniono: …)” albo „nie udało się sprawdzić folderu … (<błąd>)”); cleanmgr
     pracuje dalej.

Handler niczego sam nie usuwa, nie przejmuje własności i nie zmienia ACL (test `NeverDeletesFilesItself`).

### Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457, pl-PL), 2026-10-22:
  usunięcie przygotowanego `C:\Windows.old` przez cleanmgr, `StateFlags`, czasy i limity (skrypt `tests/vm/explore/Invoke-E4B2Exploration.ps1`, `Invoke-E4B2WindowsOldProbe`).
- `cleanmgr` (`/sageset:n`, `/sagerun:n`, n = 0–9999): https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/cleanmgr
  (MS Learn, za pomiarem z 2026-10-22).
- `StateFlagsNNNN` pod `VolumeCaches\<program obsługi>` (0 = niezaznaczone, 2 = zaznaczone):
  https://learn.microsoft.com/en-us/troubleshoot/windows-server/backup-and-storage/automating-disk-cleanup-tool (MS Learn, za pomiarem).
- Windows.old i brak powrotu po usunięciu („this can't be undone (you won't be able to go back to your previous version of
  Windows)”; system sam usuwa poprzednią wersję 10 dni po aktualizacji):
  https://support.microsoft.com/en-us/windows/delete-your-previous-version-of-windows-f8b26680-e083-c710-b757-7567d69dbb74
  (Microsoft Support, dostęp 2026-10-23).

### Wartości domyślne na świeżym 26H2
`C:\Windows.old` nie istnieje (pozycja daje `NotSupported`). `VolumeCaches`: 31 programów obsługi, w tym `Previous Installations`,
żadnej wartości `StateFlags*` – odczyt 2026-10-22 (Home i Pro).

### Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia (`reversible` nie dotyczy akcji). Odczytem zwrotnym jest istnienie folderu po
zakończeniu cleanmgr i wolne miejsce przed/po. Usuniętej poprzedniej instalacji nie da się przywrócić.

### Ryzyka i ostrzeżenia
- Czas: folder znika w kilka sekund; Oczyszczanie dysku kończyło pracę po 7 s (przebiegi handlera) albo po ok. 11 min
  (pomiar w sesji użytkownika `dso`, zadanie podniesione); przy prawdziwym, dużym Windows.old – niezmierzone. Limit czekania 45 min, po nim cleanmgr pracuje dalej w tle.
- Po potwierdzeniu nie da się przerwać: „Zatrzymaj” jest nieaktywne przez cały przebieg (cleanmgr nie jest przerywany).
- Ustawienie `StateFlags7351` istnieje tylko na czas przebiegu i dotyczy jednego programu obsługi; cudza wartość z tym numerem =
  odmowa bez zmian.
- Okno cleanmgr w sesji użytkownika: **niezmierzone** (pomiar w sesji użytkownika `dso` bez zrzutu ekranu).
- Z sesji 0 (konto Administrator przez PowerShell Direct) cleanmgr usuwa folder, ale nie kończy się w 1200 s – program uruchamiany z sesji użytkownika
  (GUI po UAC albo zadanie Harmonogramu) tego problemu nie ma (pomiar w sesji użytkownika `dso`). Uruchomienie handlera z sesji 0 – niezmierzone; według
  pomiaru z sesji 0 spodziewany wynik to `NotConfirmed` po 45 min, z folderem już usuniętym.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `cli-language-system`, `repair-windows-old-absent`, `repair-windows-old`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadki w `tests/vm/cases.psd1`, `Flow='Execute'`, wbudowany katalog, bez sieci:
- `repair-windows-old-absent` (bez `RunAs`): świeża VM bez `Windows.old` → `NotSupported`, kod 1, komunikat „nie ma czego usuwać”;
  `Check`: folderu nie ma, żadnej wartości `StateFlags7351` pod `VolumeCaches`, cleanmgr nie działa.
- `repair-windows-old` (`RunAs='dso'`, CLI z zadania Harmonogramu konta `dso` – z PS Direct cleanmgr się nie kończy, pomiar na VM), `CliTimeoutSeconds = 3000` (powyżej limitu handlera 2700 s, żeby wynik `NotConfirmed` też dotarł do raportu).
  `Setup`: zwykły folder `C:\Windows.old` jak w pomiarze na VM (pliki testowe w `Windows\System32`, `Windows\SysWOW64`,
  `Users\Public\Documents`, `Program Files\DsoTest`, `ProgramData\DsoTest`, właściciel Administratorzy, bez zmiany ACL).
  `Check`: `C:\Windows.old` nie istnieje, brak `StateFlags7351` pod wszystkimi `VolumeCaches\*`, cleanmgr nie działa.
  `Expect`: `Executed`, kod 0, komunikat „Usunięto poprzednią instalację Windows.”.

Wyniki przebiegu: sekcja „Obserwacja skutku”.

### Obserwacja skutku
Metoda: pomiar mechanizmu: przygotowany folder 200 MB, `StateFlags7351` tylko pod `Previous Installations`,
`cleanmgr /sagerun:7351`, próbki co 5 s (istnienie folderu, wolne miejsce, procesy), po przebiegu odczyt wszystkich `VolumeCaches`.
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: konto Administrator przez PowerShell Direct (sesja 0) – folder znika w ≤ 5 s, miejsce wraca (+208,8 MB),
  cleanmgr z `DismHost` żyje do limitu 1200 s (zabity); sesja użytkownika `dso` (zadanie podniesione, sesja 1) – folder znika w ≤ 5 s, cleanmgr kończy się sam
  po 641 s z wynikiem 0x0; flaga po każdym przebiegu nieobecna pod 31 kluczami.
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: konto Administrator przez PowerShell Direct jak Home; sesja użytkownika `dso` – folder znika w ≤ 5 s, koniec po 665 s, wynik 0x0.
- Sam handler (2026-10-23, `tests/vm/Invoke-VmTests.ps1 -CasesPath <tylko dwa przypadki>`, bez sieci,
  raporty poza gitem): **Passed** na Home i Pro (po 12 zaliczonych / 0 błędów). `repair-windows-old-absent`: `NotSupported`, kod 1,
  „Nie ma poprzedniej instalacji Windows – nie ma czego usuwać.”. `repair-windows-old` (CLI z zadania konta `dso`):
  `cleanmgr.exe /sagerun:7351` zakończony **kodem 0 po 7 s** (Home i Pro), `Executed` „Usunięto poprzednią instalację Windows.
  Zwolniono: 158 MB.” (Home) / „… 193 MB.” (Pro); niezależny `Check` w VM: folderu nie ma, brak `StateFlags7351` pod wszystkimi
  `VolumeCaches\*`, cleanmgr nie działa. Drugi, diagnostyczny przebieg (ten sam przypadek, `Check` dodatkowo bez działającego
  `DismHost`): Passed na obu, znowu kod 0 po 7 s, zwolniono 192 MB / 198 MB, a po wyjściu cleanmgr `DismHost` nie działa – po
  zakończeniu nic nie pracuje w tle. Dlaczego pomiar mechanizmu (sesja użytkownika `dso`: `Process` z `CreateNoWindow` w zadaniu Harmonogramu) trwał
  641/665 s, a przebieg handlera (`CreateProcessW` z DSOptimizera w zadaniu konta `dso`) 7 s – **niezmierzone**.
- Prawdziwy `Windows.old` po aktualizacji funkcji (pliki `TrustedInstaller`, kilka–kilkanaście GB, opcja powrotu w Ustawieniach):
  **do potwierdzenia na sprzęcie** – na VM nie da się go uczciwie odtworzyć bez zmiany ACL.

## repair.winget

### Co zmienia
6. Gdy po rejestracji dalej nie działa albo brak pakietu: błąd (`Failed`) „Rejestracja nie pomogła: <stan>. Zaktualizuj „Instalator aplikacji” w Microsoft Store: ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1.” Ten adres jest jedynym dodanym do `ExternalLinkPolicy` (dokładny napis; inny `ProductId` i inny schemat = odmowa).

Wersji minimalnej nie porównujemy: niezmierzona (obraz 26H2 ma jedną wersję, a starszego pakietu nie pobieramy).

### Źródła
- Pomiary na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22: wiersze 6, 6i tabeli decyzji.
- Brak innej dokumentacji MS sprawdzonej w tym zadaniu; dowód: test na VM opisany niżej.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadki `repair-winget-dso`, `repair-winget-other-account`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadki w `tests/vm/cases.psd1`:
- `repair-winget-other-account` (Administrator PS Direct, `MessageContains='uruchom DSOptimizer na koncie'`, `Check`: stan pakietu dla kont bez zmian).
- `repair-winget-dso` (`RunAs='dso'`; `Setup` psuje stan usunięciem aliasu `winget.exe` w profilu `dso`, jak w pomiarze; `Check`: `winget --version` uruchomione jako `dso` przez zadanie Harmonogramu kończy się kodem 0 z wersją). Stanu „Staged” dla App Installera nie da się przygotować (`Remove-AppxPackage` = 0x80073CFA, „part of Windows”), więc „zepsucie” to sam alias.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-winget-other-account`: **Passed** na Home i Pro (`Failed`, „… uruchom DSOptimizer na koncie <PC>\dso.”, stan pakietu bez zmian). `repair-winget-dso`: **Passed** na Home i Pro (`Executed`, „Zarejestrowano ponownie „Instalator aplikacji” … winget działa (wersja v1.11.510, odczyt zwrotny).”, `Check` `winget --version` jako `dso` = kod 0).

### Obserwacja skutku
Metoda: w procesie konta `dso` (zadanie Harmonogramu Interactive + Highest, jak DSOptimizer po UAC) usunięcie aliasu `winget.exe`, potem `Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe` i `winget --version`; surowe wyniki poza gitem.
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: po usunięciu aliasu `winget` = „Nie można odnaleźć określonego pliku”, pakiet dalej `Installed`; rejestracja po nazwie rodziny (0,4–0,5 s) przywraca alias, `winget --version` = `v1.11.510`, kod 0. `Remove-AppxPackage` dla konta: odmowa 0x80073CFA.
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: identycznie (rejestracja 0,53 s). Z siecią: `winget source list` kod 0, `winget search PowerToys` pobrał źródło i zwrócił wynik, kod 0 (akcja tego nie sprawdza).

## repair.wu-reset-full

### Werdykt 26H2
Portować jako `kind=action`, `risk=experimental` (kategoria „Naprawy”, handler C# `wu-reset-full`): wszystko z `repair.wu-reset` plus eksport i usunięcie polityk Windows Update oraz przywrócenie typów startu usług WU do wartości świeżej 26H2. Na Pro komplet polityk testowych daje w Ustawieniach „Ustawieniami usługi Windows Update zarządza Twoja organizacja.” i nieaktywny przycisk, a po usunięciu klucza komunikat znika.

### Co zmienia
Handler C# (`src/DSOptimizer.Core/Repair/WindowsUpdateReset.cs`, wariant `full`). Kroki ponad `repair.wu-reset`:
1. Najpierw odmowa: `IDomainInfo.IsDomainJoined()` (`Win32_ComputerSystem.PartOfDomain`) = `true` → `Refused` „Komputer jest w domenie: polityki Windows Update ustawia administrator domeny.”; `null` → `Refused` „Nie udało się sprawdzić, czy komputer jest w domenie.” Nic nie jest zmieniane.
2. Odczyt usług obejmuje też `UsoSvc` (typ startu do kroku 5; `UsoSvc` nie jest zatrzymywany).
3. Kopia polityk, przed jakąkolwiek zmianą: gdy klucz `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` istnieje – `%SystemRoot%\System32\reg.exe export "<klucz>" "<backups>\wu-policies-<rrrrMMdd-HHmmss>.reg" /y` (`System32ToolRunner`, eksport obejmuje podklucz `AU`) i sprawdzenie, że plik ma rozmiar > 0. `<backups>` = `%ProgramData%\DSOptimizer\backups`, tworzony z zaufanym ACL przy pierwszej kopii (`SecureDirectory.Ensure`), nie przy starcie programu. Nieczytelny klucz, eksport z kodem ≠ 0, pusty plik albo niedostępny katalog kopii → `Failed` „… polityki zostają bez zmian. Nic nie zmieniono.” (usługi i foldery nietknięte). Brak klucza → bez pliku, linia „Brak polityk Windows Update.”
4. Zatrzymanie usług i przeniesienie folderów jak w `repair.wu-reset` (wszystko albo nic). Gdy ten etap się nie uda, polityki zostają, a plik `.reg` zostaje w `<backups>` (ścieżka w wyniku).
5. Usunięcie polityk, po przeniesieniu folderów, przed startem usług: `IRegistry.DeleteKeyTree` klucza z podkluczami (tylko gdy kopia powstała), z odczytem zwrotnym (klucza nie ma). Błąd usunięcia albo klucz nadal jest → `Failed` (po przywróceniu usług) ze ścieżką kopii i podpowiedzią `reg import "<plik>"`.
6. Start usług jak w `repair.wu-reset`.
7. Typy startu (tylko gdy wszystko wyżej się udało): zapis `<backups>\wu-services-<rrrrMMdd-HHmmss>.txt` (UTF-8 z BOM, zaufany ACL; nazwa i typ startu sprzed oraz podpowiedź `sc.exe config`), potem `IServiceManager.SetStartType` tylko tam, gdzie typ różni się od tabeli niżej, z odczytem zwrotnym. Nieudany zapis kopii = ostrzeżenie i typy startu bez zmian; odmowa zapisu typu albo rozjazd odczytu = ostrzeżenie z nazwą usługi, bez porażki całości.
8. Stałe ostrzeżenie w wyniku: „Na komputerze zarządzanym przez Intune/MDM usunięte polityki mogą wrócić przy następnej synchronizacji.” (program nie wykrywa MDM).

Gdy przebieg zatrzyma się po kroku 5, a przed krokiem 7 – nie było żadnego folderu do przeniesienia albo nie udało się ponownie uruchomić usług – wynik to `Failed`, a nagłówek kończy się zdaniami „Polityki Windows Update zostały już usunięte (kopia: <plik>; przywrócenie: reg import "<plik>").” (tylko gdy polityki były i zostały usunięte) oraz „Typy startu usług nie zostały zmienione.”; ostrzeżenie MDM jest w wyniku także wtedy.

`msiserver`, `WaaSMedicSvc` i `DoSvc` nigdy nie są zmieniane: zapis typu startu kończy się odmową 5 także dla Administratora (pomiar), a `DoSvc` ma różne wartości na Home i Pro. Wynik wspomina o którejś tylko, gdy jest wyłączona (`Disabled`). Bez rejestracji DLL (`regsvr32`), bez modułów spoza systemu, bez ruszania `WaaSMedicSvc`.

### Źródła
- Brak dokumentacji MS sprawdzonej w tym zadaniu (strony polityk Windows Update nie były pobierane); dowód: test na VM opisany niżej. Skutku polityk na sam skan (offline) nie zmierzono, więc diagnoza i opis nie obiecują, że każda wartość blokuje aktualizacje.

### Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia (bez journala). Ręczny powrót: `reg import "<backups>\wu-policies-<znacznik>.reg"` (pomiar: przywraca oba klucze 1:1) i typy startu z `wu-services-<znacznik>.txt` (`sc.exe config <nazwa> start= …`). Ścieżki obu plików są w wyniku.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `repair-wu-reset-full`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `repair-wu-reset-full` (`Flow=Execute`): `Setup` zapisuje 6 polityk testowych z pomiaru (`WUServer`/`WUStatusServer` = `http://dso-wsus.invalid:8530`, `DisableWindowsUpdateAccess`/`SetDisableUXWUAccess` = 1, `AU\NoAutoUpdate` = 1, `AU\UseWUServer` = 1) i ustawia `UsoSvc` na `Disabled`; `Check` wymaga: klucza polityk nie ma, plik `wu-policies-*.reg` w `C:\ProgramData\DSOptimizer\backups` zawiera `WUServer`, typy startu = tabela wyżej, `wuauserv`/`bits`/`cryptsvc` działają. `Cleanup` usuwa klucz polityk i katalog kopii (VM i tak wraca do checkpointu). Dopisany w `tests/vm/cases.psd1`.

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-wu-reset-full`: **Passed** na Home i Pro (`Executed`; kopia `wu-policies-*.reg` z `WUServer`, `wu-services-*.txt`, klucz polityk usunięty, typy startu jak na świeżym 26H2, usługi działają). Uwaga: w pierwszym przebiegu samych przypadków Napraw (`repair-1`) na Home jeden raz `bits` nie wystartował ponownie (`Failed` „Nie udało się ponownie uruchomić usług: bits.”, `NotRestored`: „Nie można uruchomić usługi bits”) – uczciwy wynik, ale przyczyny nie ustalono: w 5 kolejnych próbach (także zaraz po `repair.wu-reset`, jak w tamtym przebiegu) i w 2 kolejnych przebiegach `bits` startował; do obserwacji.

### Obserwacja skutku
Metoda: test na VM (`tests/vm/explore/Invoke-E4B1Exploration.ps1`): zapis 6 polityk razem i każdej osobno, zrzut strony Windows Update w Ustawieniach (komunikat organizacji, stan przycisku „Sprawdź aktualizacje”), `reg export` / `reg delete` / `reg import` z porównaniem wartości, `ChangeServiceConfig` dla każdej usługi WU; surowe wyniki poza gitem.
- **Home** (`DSO-26H2-Home`, 26300.9457), 2026-10-22: 6 polityk razem i każda osobno – brak komunikatu w Ustawieniach, „Sprawdź aktualizacje” aktywny (skutku widocznego w UI nie ma; skutku na skan offline nie da się zmierzyć). `reg export` klucza zapisuje też `AU` (jeden plik), `reg delete` usuwa całość, `reg import` przywraca 1:1. `ChangeServiceConfig`: `wuauserv`, `bits`, `cryptsvc`, `UsoSvc` OK; `msiserver`, `WaaSMedicSvc`, `DoSvc` odmowa 5. Reset usług i folderów jak w `repair.wu-reset`.
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: 6 polityk razem → „Ustawieniami usługi Windows Update zarządza Twoja organizacja.” i nieaktywny przycisk; osobno komunikat i blokadę daje tylko `SetDisableUXWUAccess`, pozostałe 5 bez widocznego skutku. Po usunięciu klucza komunikat znika, `reg import` przywraca stan 1:1. `ChangeServiceConfig` jak Home (`wuauserv` Disabled i powrót – WaaSMedic nie przywraca w 10 s). Reset usług i folderów oraz historia aktualizacji jak w `repair.wu-reset`.

## repair.wu-reset

### Werdykt 26H2
Portować jako `kind=action`, `risk=caution` (kategoria „Naprawy”, handler C# `wu-reset`): na 26H2 Home i Pro usługi Windows Update dają się zatrzymać i przywrócić, oba foldery robocze (`SoftwareDistribution`, `catroot2`) dają się przenieść, a Windows od razu tworzy nowe. Skutek widać w Ustawieniach (historia aktualizacji wyczyszczona, aktualizacje pobierają się od nowa i instalują).

### Co zmienia
Handler C# (`src/DSOptimizer.Core/Repair/WindowsUpdateReset.cs`), bez skryptu PowerShell. Kroki:
1. Odczyt usług `wuauserv`, `bits`, `cryptsvc` (`IServiceManager.Query`). Brak usługi = pominięta z ostrzeżeniem; brak dostępu albo błąd odczytu = `Failed` „… Nic nie zmieniono.” przed zmianami.
2. Zatrzymanie działających, w tej kolejności, limit 30 s każda: `wuauserv` i `bits` przez `StopService`, `cryptsvc` przez `StopServiceWithDependents` razem z działającymi usługami zależnymi odczytanymi z systemu (`GetRunningDependents` = `EnumDependentServices`; na świeżej 26H2: `AppIDSvc` i sterownik `applockerfltr`). Program zapamiętuje, które działały. `UsoSvc` i `msiserver` nie są zatrzymywane (Restart Manager: nie trzymają żadnego z folderów, a ich zatrzymanie nic nie zmienia). Błąd zatrzymania = start zatrzymanych z powrotem i `Failed` „Nie udało się zatrzymać usługi <nazwa>: … Nic nie zmieniono.”
3. Przeniesienie `%SystemRoot%\SoftwareDistribution`, potem `%SystemRoot%\System32\catroot2` na `<folder>.dso-<rrrrMMdd-HHmmss>` (czas lokalny z `IClock`; kolizja nazwy = `-2`, `-3`…). Brak folderu = krok pominięty z adnotacją (na świeżym Home `SoftwareDistribution` nie istnieje, dopóki `wuauserv` nie wystartuje). Błąd drugiego przeniesienia = cofnięcie pierwszego, przywrócenie usług, `Failed` z nazwą blokującego folderu; błąd cofnięcia trafia do `NotRestored` („Folder … jest pod nazwą …. Windows mógł już utworzyć nowy folder … – najpierw go przenieś albo usuń, potem przywróć nazwę. Kolejny reset w DSOptimizerze usunie kopię … jako starszą.”).
4. Start zatrzymanych w odwrotnej kolejności: `cryptsvc`, jego zależne (w kolejności startu), `bits`, `wuauserv`. O przywróceniu decyduje odczyt stanu (`Query`), nie kod `Start`: sterownik, który wystartował sam razem z `AppIDSvc`, liczy się jako przywrócony. Usługa, która nie działa po starcie = `NotRestored` i `Failed`.
5. Diagnoza polityk (tylko odczyt): wartości `WUServer`, `WUStatusServer`, `DisableWindowsUpdateAccess`, `SetDisableUXWUAccess` w `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` oraz `NoAutoUpdate`, `UseWUServer` w podkluczu `AU`, jeśli istnieją, trafiają do wyniku jako „Polityka: <nazwa> = <wartość>” + „Mogą być przyczyną problemu; usuwa je pozycja »Zresetuj Windows Update i usuń blokady« (z kopią).” Nic nie jest zmieniane.
6. Odczyt zwrotny: usługi działające przed resetem działają, kopie z tego przebiegu istnieją. Rozjazd = `Failed` z listą. Sukces = `Executed` z listą kroków, ścieżkami kopii i ostrzeżeniem o historii aktualizacji.
7. Dopiero po sukcesie: usunięcie starszych kopii `<folder>.dso-*` obok oryginału (`ListSiblingDirectories`, tylko nazwy pasujące do wzorca `<folder>.dso-rrrrMMdd-HHmmss[-N]`, bez kopii z tego przebiegu); zostaje jedna najnowsza. Błąd usunięcia = ostrzeżenie.

Usługi chronione przez system: `msiserver`, `WaaSMedicSvc`, `DoSvc` nigdy nie są zmieniane; wynik wspomina o którejś tylko, gdy jest wyłączona (`Disabled`).

### Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22, trzy przebiegi (Home bez sieci, Pro z siecią, Pro ze wszystkimi fazami pomiaru): zatrzymanie usług i przeniesienie folderów, `catroot2` razem z usługami zależnymi, historia aktualizacji po resecie (z siecią tylko Pro).
- Brak dokumentacji MS sprawdzonej w tym zadaniu (strony o resecie składników Windows Update nie były pobierane); dowód: test na VM opisany niżej.

### Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia (nie ma journala). Ślad: plik logu i wynik z listą kroków. Stare foldery zostają jako kopie `.dso-*` (ścieżki w wyniku), więc ręczny powrót jest możliwy przy zatrzymanych usługach.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `repair-wu-reset`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przypadek `repair-wu-reset` (`Flow=Execute`): `Setup` tworzy starą kopię `C:\Windows\SoftwareDistribution.dso-20000101-000000`; `Check` wymaga, by `wuauserv`, `bits`, `cryptsvc` działały, istniała dokładnie jedna kopia `SoftwareDistribution.dso-*` i dokładnie jedna `catroot2.dso-*`, a stara kopia zniknęła. Dopisany w `tests/vm/cases.psd1`. Później `Check` porównuje też stan `AppIDSvc` (`Win32_Service`) i sterownika `applockerfltr` (`Win32_SystemDriver`) ze stanem zapisanym w `Setup` (zależne wracają do stanu sprzed).

Przebieg VM (2026-10-22, pełny `tests/vm/Invoke-VmTests.ps1`; raporty poza gitem): Home i Pro po 722 zaliczone / 0 błędów / 25 pominiętych (6 przypadków ze `Skip` spoza kategorii Naprawy). `repair-wu-reset`: **Passed** na Home i Pro (`Executed`; zatrzymane `wuauserv`, `bits`, `cryptsvc` razem z `applockerfltr` i `AppIDSvc`, foldery przeniesione na `.dso-<znacznik>`, stara kopia usunięta, usługi i zależne z powrotem w stanie sprzed).

### Obserwacja skutku
Metoda: test na VM (`tests/vm/explore/Invoke-E4B1Exploration.ps1`), zatrzymanie usług przez `ControlService` i `ServiceController.Stop()`, Restart Manager dla obu folderów, przeniesienie folderów, odczyt plików po starcie usług, API historii aktualizacji i strona Ustawień (zrzuty w surowych wynikach poza gitem).
- **Home** (`DSO-26H2-Home`, 26300.9457, bez sieci), 2026-10-22: `cryptsvc` przez `ControlService(STOP)` = kod 1051 (działają `AppIDSvc` i `applockerfltr`); `ServiceController.Stop()` zatrzymuje wszystkie trzy w ok. 0,5 s, potem `catroot2` daje się przenieść. `SoftwareDistribution` nie istnieje do startu `wuauserv`. Po starcie usług nowy `catroot2` (39 plików bazy `edb*`) jest w sekundzie 0; wszystkie usługi wracają do stanu sprzed (`applockerfltr` startuje sam razem z `AppIDSvc`, jego jawny start zgłasza „już działa”). Historia bez sieci: pusta przed i po.
- **Pro** (`DSO-26H2-Pro`, 26300.9457), 2026-10-22: zatrzymanie i przeniesienie jak Home; nowy `SoftwareDistribution` (DataStore, Download, ReportingEvents.log) w sekundzie 0 po starcie `wuauserv`. Z siecią: przed resetem 2 wpisy historii (sterownik + definicje Defendera); po resecie API historii zwraca 0, w Ustawieniach znika wpis sterownika, zostaje „Aktualizacje definicji (1)”. Po podłączeniu sieci WU sam zainstalował 2 aktualizacje (wynik Succeeded), strona Windows Update bez błędu.

## tools.netfx35

### Co zmienia
Handler C# `netfx35` (`NetFx35Handler`), bez skryptu:
1. Strażnik `ServicingGuard`: działający proces `dism`, `sfc` albo `cleanmgr` = `Refused` „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.”, nic nie startuje.
3. Krok 2 z 2 „Pobieranie i włączanie”: `%SystemRoot%\System32\dism.exe /Online /English /Enable-Feature /FeatureName:NetFx3 /All /NoRestart`, limit = `timeoutSeconds` = 2700 s. Pliki pobiera Windows z Windows Update. Procent z paska DISM idzie do okna postępu.

DISM działa przez `IServicingToolRunner`: poza Job Objectem, bez zabijania, bez „Zatrzymaj”.

### Źródła
- Test na VM 26H2 Home (build 26300.9457, en-US), 2026-12-27/28: stan, kody wyjścia, czas, rejestr i program testowy; próbki wyjścia DISM w `tests/DSOptimizer.Tests.Unit/Repair/Samples/netfx35-*.txt`.

### Test VM
Przypadek `tools-netfx35-offline` w `tests/vm/cases.psd1`: `Flow='Execute'`, VM bez sieci, oczekiwane `Failed`, kod 1 i komunikat o internecie; `Check`: składnik dalej wyłączony, bez klucza `NDP\v3.5`, `dism.exe` nie działa. Cała akcja z siecią przez program (wersja próbna 4.0.9, 2026-12-28, build 26300.10251) przeszła na Pro (en-US) i Home (pl-PL).

### Obserwacja skutku
- **Home** (`DSO-EN-Home`, 26300.9457), 2026-12-27/28: włączanie kod 0 po 517 s i 372 s (dwa przebiegi od czystej VM), stan `Enabled`, `Install` = 1, `Version` = `3.5.30729.4926`, bez wymaganego restartu. Przed włączeniem nie było kompilatora `%SystemRoot%\Microsoft.NET\Framework64\v3.5\csc.exe` ani `v2.0.50727\mscorwks.dll`. Po włączeniu kompilator zbudował program testowy (kod 0), a program wypisał `CLR=2.0.50727.9179` (kod 0).
- **Home** (`DSO-PL-Home`, 26300.10251), 2026-12-28, przez program: pierwsze uruchomienie włączyło składnik, drugie zwróciło „.NET Framework 3.5 jest już włączony – nic nie zmieniono.”
- **Pro** (`DSO-EN-Pro`, 26300.10251), 2026-12-28, przez program: to samo sprawdzenie przeszło. DISM uruchamianego wprost ani programu testowego na Pro nie mierzono.

## tools.restart-explorer

### Werdykt 26H2
Portować jako `kind=action`, `risk=safe` (alias z poprzedniej wersji `tool_restart_explorer`): na VM 26H2 Home i Pro zatrzymanie powłoki przez `Stop-Process -Force` kończy się wznowieniem jej przez winlogon w nie więcej niż 1,42 s, z tokenem użytkownika (`Limited`), więc pozycja nie powtarza błędu poprzedniej wersji (aplikacja sama uruchamiała `explorer.exe` i dostawała podniesiony Eksplorator).

### Co zmienia
Nie zapisuje rejestru, usług ani plików; zatrzymuje wszystkie powłoki Eksploratora zalogowanego użytkownika (SID `$UserSid`) w jego sesji i sprawdza, czy wróciła nowa. Skrypt (`script.apply`) działa wyłącznie przez trzy helpery zdefiniowane w skrypcie (testy jednostkowe podmieniają je, bez prawdziwego polecenia):
1. `Get-DsoAutoRestartShell` – tylko ODCZYT `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon`, wartość `AutoRestartShell` (64-bitowy widok rejestru). Wartość inna niż 1 (w tym 0) albo jej brak: `Failed` („AutoRestartShell = … – winlogon nie wznowi Eksploratora; nic nie zatrzymano”), bez zatrzymania. Zapisu tej wartości akcja nigdy nie robi.
2. `Get-DsoUserShellProcess` – procesy `explorer.exe` (Win32_Process) z właścicielem o SID równym `$UserSid` (SID zalogowanego użytkownika przekazany skryptowi: jedyny właściciel `explorer.exe` w sesji Windows, w której działa program, także przez Pulpit zdalny, wg `InteractiveUserContext`; to nie musi być konto, które uruchomiło DSOptimizer, gdy aplikację podniesiono innym kontem admina) i polem `CommandLine`. Skrypt zostawia tylko powłokę: linia poleceń BEZ `/factory`. Procesy `explorer.exe /factory,{…} -Embedding` (rodzic `svchost.exe`) to hosty okien, nie powłoka: ich zatrzymanie nie daje powrotu, więc nigdy nie są zatrzymywane. Brak powłoki: `Failed` („brak Eksploratora użytkownika …; nic nie zatrzymano” + instrukcja Menedżera zadań). Wartość `AutoRestartShell` musi być typu DWORD równego 1 (REG_SZ „1”, QWORD i BINARY są odrzucane z podaniem typu).
3. `Stop-DsoShellProcess` – `Stop-Process -Id <PID> -Force` (zmierzone na VM). `taskkill` nie jest używany (na powłoce nie był mierzony).

Przebieg: odczyt `AutoRestartShell` → wybór powłok `$UserSid` bez `/factory` → ustalenie sesji (wszystkie znalezione powłoki muszą być w jednej sesji, inaczej `Failed` bez zatrzymania: nie wiadomo, którą restartować) → zatrzymanie wszystkich znalezionych powłok tego konta w tej sesji (zwykle jedna; gdyby znaleziono kilka, nie da się wiarygodnie wskazać „tej właściwej”, więc zatrzymanie wszystkich to zabezpieczenie, a nie zmierzony scenariusz) → pętla co 0,5 s, limit 10 s liczony zegarem (Stopwatch), a nie liczbą prób; błąd odczytu procesów w trakcie czekania (np. proces zniknął w trakcie zapytania CIM) oznacza „jeszcze nie ma” i trafia do komunikatu `Failed`: sukces = powłoka tego samego SID w tej samej sesji (bez `/factory`) o PID innym niż zatrzymane → `Executed` „Explorer zrestartowany przez winlogon: PID a → b”. Brak nowej powłoki w 10 s: `Failed` z instrukcją Microsoftu „Menedżer zadań > Uruchom nowe zadanie > explorer.exe” (to krok ręczny, aplikacja niczego nie uruchamia). `timeoutSeconds` pozycji = 30 (większy niż limit 10 s). Gdy program nie potrafi ustalić zalogowanego użytkownika, akcja odmawia i radzi uruchomić DSOptimizer ponownie w jego sesji, a przy braku paska zadań najpierw `explorer.exe` z Menedżera zadań.

Skrypt NIGDY nie uruchamia `explorer.exe` (ani `Start-Process`, ani `&`): podniesiony Eksplorator w poprzedniej wersji powstawał właśnie z procesu aplikacji. Test harnessu pilnuje tego bezpiecznikami (`Start-Process`, `explorer`, `taskkill` rzucają przy wywołaniu bez podmiany).

### Źródła
  - `Stop-Process -Force` na powłoce (`C:\Windows\Explorer.EXE`) użytkownika `dso`: nowa powłoka po 136–1416 ms (rozdzielczość pętli 500 ms), rodzic `userinit.exe`, ta sama sesja (1), właściciel `dso`, token `Limited` (niepodniesiony).
  - Konto `dso` ma obok powłoki kilka procesów `C:\Windows\explorer.exe /factory,{5BD95610-9434-43C2-886C-57852CC8A120} -Embedding` (rodzic `svchost.exe`). Wybór „najstarszy proces” zawiódł w przebiegu, a zatrzymanie procesu `/factory` nie dało powrotu powłoki – dlatego kryterium to linia poleceń bez `/factory`.
  - Poprzednia wersja (`Start-Process C:\Windows\explorer.exe` z procesu admina): w sesji 0 powstał osobny, podniesiony Eksplorator Administratora; w sesji użytkownika uruchomiony proces kończy się kodem 1 i przekazuje okno do istniejącej powłoki.
- Decyzja projektowa (2026-10-19).

### Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia (nic nie jest zapisywane, nie ma journala). Dowodem skutku jest nowa powłoka (inny PID) tego samego konta w tej samej sesji, sprawdzona w skrypcie; sam kod wyjścia 0 bez niej nie jest możliwy.

### Ryzyka i ostrzeżenia
- `risk=safe`: niczego nie zapisuje; skutek uboczny to możliwe zamknięcie okien Eksploratora plików hostowanych w powłoce (operacje kopiowania w nich przerwane; okna `CabinetWClass` bywają w procesach `/factory`, których akcja nie zatrzymuje – dane VM) oraz zniknięcie paska zadań i pulpitu na kilka sekund (zmierzone do ok. 1,4 s).
- Token: pomiar VM pokazał, że wznowiona przez winlogon powłoka ma token `Limited` konta użytkownika, więc pozycja nie wymaga ostrzeżenia o podniesionym tokenie (w przeciwieństwie do poprzedniej wersji).
- Ręczne „Zakończ zadanie” w Menedżerze zadań na „Eksplorator Windows” NIE dało powrotu pulpitu (klik ręczny, 2026-10-19, VM Pro). To inny mechanizm niż `Stop-Process -Force` użyty w akcji; przyczyny dane nie wyjaśniają, więc dokument nie obiecuje powrotu po ręcznym zakończeniu z Menedżera. Gdy powłoka nie wraca (także po akcji): Menedżer zadań > Uruchom nowe zadanie > `explorer.exe`.

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `tools-restart-explorer`. Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

Przebieg VM `20261019-110405` (2026-10-19, build 26300.9457): Home (`DSO-26H2-Home`) i Pro (`DSO-26H2-Pro`), `tests/vm/Invoke-VmTests.ps1`. Raporty lokalne poza gitem. Przebieg łącznie: Home 401 zaliczonych / 0 błędów / 29 pominiętych, Pro 401 / 0 / 29 (`main` 313/0/29 + przebiegi Reboot); w przypadkach tej pozycji `CleanupError` puste.
- `tools-restart-explorer` (`Flow=Execute`, `Catalog=BuiltIn`): **Passed** na Home i Pro (`Executed`). `Setup` zapisuje PID jedynej powłoki `dso` (bez `/factory`) i sesję do `C:\dso\restart-explorer-pid.txt` (rzuca, gdy powłok jest inna liczba niż 1); `Check` w pętli (15 s co 0,5 s) szuka powłoki `dso` bez `/factory` o innym PID w tej samej sesji; `Cleanup` usuwa plik.
- Test na VM w sesji użytkownika `dso` (zadanie podniesione): `Stop-Process -Force` na powłoce `dso` → nowa powłoka w maks. 1,42 s, rodzic `userinit.exe`, sesja 1, token `Limited`; `AutoRestartShell` = DWORD 1. Runner nie widzi pulpitu, więc wznowienie paska i pulpitu wzrokowo nie jest zaliczone w Check.
- Klik ręczny (VM Pro, sesja `dso`, 2026-10-19): Menedżer zadań > „Eksplorator Windows” > „Zakończ zadanie” **nie przywrócił** paska ani pulpitu (trzeba było Uruchom nowe zadanie > `explorer.exe`). To inny mechanizm niż `Stop-Process -Force` w akcji; dokument nie obiecuje powrotu po ręcznym zakończeniu z Menedżera (zob. „Ryzyka i ostrzeżenia”).
- **Smoke z prawdziwym `DSOptimizer.exe` w sesji `dso`: nie sprawdzono ręcznie w programie** (do potwierdzenia). Niewykonany; pozycja wchodzi do `main` z tym zastrzeżeniem.
- Do smoke należy też wzrokowe sprawdzenie, że po akcji wraca pasek i pulpit.

## tools.winutil

### Werdykt 26H2
Portować jako `kind=action`, `risk=caution`, z handlerem C# `winutil` (wcześniej cienki launcher): pozycja pobiera oficjalny `winutil.ps1` z najnowszego stabilnego wydania na GitHubie, sprawdza SHA256 i otwiera go w osobnym oknie PowerShell. Niczego więcej nie robi. To cudzy kod z internetu uruchamiany jako admin, którego treści DSOptimizer nie ocenia.

To **drugi wyjątek** od zasady „program sam niczego nie pobiera” (pierwszy: RustDesk z GitHuba). Zakres: jeden plik (`winutil.ps1`), jedno repo (`ChrisTitusTech/winutil`), jedno źródło (`releases/latest`); reguły w kodzie (`src/DSOptimizer.Core/Tools/WinUtilSource.cs`), nie w JSON.

### Co zmienia
Samo DSOptimizer nic w systemie nie zmienia poza plikiem skryptu w folderze pobrań. Handler `WinUtilHandler` (`src/DSOptimizer.Core/Tools/WinUtilHandler.cs`):
1. `GET https://api.github.com/repos/ChrisTitusTech/winutil/releases/latest` (limit 15 s, `Accept: application/vnd.github+json`).
2. `WinUtilSource.TryParseRelease`: bez `prerelease`/`draft`, tag z cyfr (`26.10.07`), dokładnie jeden asset `winutil.ps1`, `size` ≤ 5 MB, `digest` `sha256:` (bez niego = odmowa), duplikaty kluczy JSON = zła odpowiedź.
3. `WinUtilSource.IsAllowedDownloadUrl`: https, host `github.com`, ścieżka dokładnie `/ChrisTitusTech/winutil/releases/download/<tag>/winutil.ps1`, bez `%`, zapytania i fragmentu.
4. Pobranie do `%ProgramData%\DSOptimizer\downloads\<guid>.ps1` (zaufany ACL, ten sam folder co RustDesk) przez `WebDownloader`: przekierowania tylko na `release-assets.githubusercontent.com`/`objects.githubusercontent.com` przez https, limit 5 MB i 2 min.
5. SHA256 pliku na dysku liczony tuż przed startem = `digest` z API (różnica = plik usunięty, nic nie startuje).
6. `powershell.exe -NoExit -NoProfile -ExecutionPolicy RemoteSigned -File "<plik>"` przez `ShellProcessLauncher` (CreateProcess stałej ścieżki PowerShell 5.1, poza Job Objectem, bez czekania). Okno dziedziczy podniesienie DSOptimizera (manifest `requireAdministrator`).

Każda porażka po utworzeniu ścieżki usuwa plik. Po starcie plik zostaje (PowerShell czyta go po uruchomieniu) i jest usuwany przy kolejnym pobraniu (WinUtil albo RustDesk), gdy ma ponad 24 h (sprzątanie osieroconych pobrań w `DownloadFolder.NewDownloadPath`; bez kolejnego pobrania plik zostaje). Log programu dostaje linię INFO: tag, ścieżka, bajty, SHA256. Przed pobraniem handler raportuje (wyjście akcji, `IProgress<string>`) jedną linię postępu „Pobieranie WinUtil <tag> z GitHuba…”.

Wyniki (dokładne teksty w handlerze): sukces „Otwarto okno WinUtil <tag> (plik z wydania GitHuba, SHA256 zgodny).”; bez sieci albo po limicie „Nie wykonano – brak połączenia z GitHubem.”; HTTP 403/429 „Nie wykonano – GitHub chwilowo odmawia (limit zapytań).”; inne kody, odrzucone przekierowanie i adres pobrania spoza wzorca z pkt 3 (nic nie pobrano) „Nie wykonano – GitHub zwrócił nieoczekiwaną odpowiedź.”; odmowa reguł wydania „Nie wykonano – <powód>.”; brak assetu „Nie wykonano – najnowsze wydanie WinUtil nie ma pliku winutil.ps1.”; plik ponad limit albo zły SHA256 „Nie wykonano – pobrany plik nie przeszedł sprawdzenia.”; błąd startu okna „Nie wykonano – nie udało się otworzyć okna PowerShell: <komunikat>.” Wszystkie porażki = `Failed`.

### Źródła
- README WinUtil (https://raw.githubusercontent.com/ChrisTitusTech/winutil/main/README.md), sekcja „Quick Start”: „WinUtil must be run as Administrator because it performs system-wide changes.” Dawne polecenie z README (`irm … | iex`) zastąpione plikiem z wydania; tekst polecenia zniknął z katalogu (znany wzorzec łapany przez skanery).
- Pomiar na VM (2026-10-26, Home i Pro z siecią i aktualnymi sygnaturami Defendera 1.461.204.0). Wariant B (`winutil.ps1` z wydania, SHA256 = `digest`, `-ExecutionPolicy RemoteSigned -File`) otwiera okno „WinUtil 26.10.07” z GUI na obu edycjach, zero detekcji Defendera; stąd `WinUtilSource.ExecutionPolicy = "RemoteSigned"`. Dawne `irm … | iex` też nie było blokowane w tych warunkach – zmiana zostaje, bo usuwa znany wzorzec i daje uczciwy komunikat bez sieci.

### Ryzyka i ostrzeżenia
- Wymaga sieci; bez niej nic się nie otwiera (wcześniej okno otwierało się z błędem `irm`).

### Test VM
Przebieg VM z 2026-11-05 (build 26300.9457) na Windows 11 26H2 po angielsku i po polsku: `DSO-EN-Home` i `DSO-PL-Home` (Core), `DSO-EN-Pro` i `DSO-PL-Pro` (Professional), na każdej **Passed**: przypadek `tools-winutil-offline`; przypadek `tools-winutil-effect` pominięty (skutek z siecią sprawdza osobny test z siecią; zwykły przebieg VM jest bez sieci). Na każdej VM pełny przebieg: 861 zaliczonych, 0 błędów, 25 pominiętych. Niżej wcześniejsze przebiegi na polskim Windows.

- `tools-winutil-offline` (`Flow=Execute`, `Catalog=BuiltIn`, VM bez sieci): oczekiwane `Failed` z kodem 1 i komunikatem „brak połączenia z GitHubem”; `Check` = brak `powershell.exe` z `-File` wskazującym `C:\ProgramData\DSOptimizer\downloads\*.ps1` i brak plików `*.ps1` w `downloads`. Wynik przebiegu (`Invoke-VmTests.ps1`, VM bez sieci, 2026-10-26): **Passed na obu edycjach** – Pro 799 / 0 / 25 pominiętych, Home 799 / 0 / 25 (`tools-winutil-offline` zielony na Pro i Home).
- `tools-winutil-effect`: **Skipped** (powód: skutek z siecią pokrywa osobny pomiar na VM z siecią). Okno i GUI WinUtil z siecią zmierzone na VM (wyżej, wariant B).
- Dawny przypadek `tools-winutil-launch` (2026-10-19, Passed na Home i Pro) usunięty razem z poleceniem `irm … | iex`.
