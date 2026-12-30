# repair.disk-cleanup – Wyczyść dysk

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: bezpieczne (kategoria „Naprawy”, długa naprawa z oknem postępu). Stały zestaw kroków; sposób wykonania każdego wybrano pomiarem na VM 26H2 Home i Pro: bezpośrednie usuwanie plików, cmdlet dla Optymalizacji dostarczania, DISM dla magazynu składników. **Bez `cleanmgr`**: na VM Home i Pro „Temporary Files” uruchomione poza sesją użytkownika nie zakończyło się w limicie 1200 s, zwolniło netto ok. 18 MB i usunęło tylko plik sprzed 10 dni, nie ten sprzed 2 dni. Zysk z Optymalizacji dostarczania na VM był mały (pliki pobierane w tej chwili zostają); duży zysk po zakończonych pobraniach jest **do potwierdzenia na sprzęcie**.

## Co zmienia
1. Gdy działa już proces `dism`, `sfc` albo `cleanmgr`, program odmawia (`Refused`): „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.” Nic nie startuje. Potem odczytuje wolne miejsce na dysku systemowym.
2. Krok 1 z 6 „Pliki tymczasowe systemu”: usuwa z `%SystemRoot%\Temp` pliki starsze niż 24 h i puste stare podfoldery. Plik otwarty przez jakikolwiek program zostaje jako „w użyciu”. Dowiązania (junction, link) są usuwane jako sam link, ich cel zostaje nietknięty. Sam folder zostaje. Brak folderu = pominięty.
3. Krok 2 z 6 „Pliki tymczasowe konta”: to samo w `<profil>\AppData\Local\Temp` zalogowanego konta. Profil pochodzi z wartości `ProfileImagePath` klucza `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\<SID>`. Krok jest pomijany z adnotacją, gdy nie wiadomo, kto jest zalogowany (program nie czyści zamiast niego własnego konta), albo gdy ścieżki profilu nie ma lub nie jest pełną ścieżką lokalną.
4. Krok 3 z 6 „Optymalizacja dostarczania”: `Delete-DeliveryOptimizationCache -Force`; brak polecenia = pominięty, błąd polecenia = błąd kroku. Program nie odczytuje potem rozmiaru pamięci podręcznej, a jedynym dowodem jest brak błędu, więc wynik mówi „wykonano – polecenie zakończyło się bez błędu (pliki pobierane w tej chwili zostają)”, nie „wyczyszczono”. Po limicie 20 min polecenie jest przerywane i krok kończy się błędem; razem z limitem DISM w kroku 5 najgorszy przypadek to ok. 40 min czekania.
5. Krok 4 z 6 „Pobrane aktualizacje”: brak `%SystemRoot%\SoftwareDistribution\Download` = pominięty bez ruszania usług. Inaczej program zatrzymuje działające `wuauserv` i `bits`, usuwa całą zawartość folderu poza plikami w użyciu i przywraca usługi z odczytem ich stanu. Usługa nie stanęła = krok pominięty, usługi wracają do stanu sprzed. Usługa nie wróciła = błąd kroku i wpis „nie przywrócono”.
6. Krok 5 z 6 „Magazyn składników”: `%SystemRoot%\System32\dism.exe /Online /Cleanup-Image /StartComponentCleanup` **bez** `/ResetBase`, limit czekania 20 min. Kod 0 = wykonano, 3010 = wykonano z restartem (**niezmierzone**), inny = błąd z kodem i `%SystemRoot%\Logs\DISM\dism.log`. Po limicie: „nadal działa w tle po 20 min – program przestał czekać, a DISM pracuje dalej”, wynik całości `NotConfirmed`. O sukcesie decyduje kod wyjścia, **nie** linia `Number of Reclaimable Packages` z `/AnalyzeComponentStore`, bo na VM zostawała także po czyszczeniu.
7. Krok 6 z 6 „Miniatury konta”: pliki `thumbcache_*.db` w `<profil>\AppData\Local\Microsoft\Windows\Explorer` (bez podfolderów, bez `iconcache_*`); zablokowane pomijane i liczone. Eksplorator tworzy miniatury od nowa. Warunek konta jak w kroku 2.
8. Wynik z ilością zwolnionego miejsca, zaokrągloną w dół. Gdy wolnego miejsca ubyło: „nie da się uczciwie podać zwolnionego miejsca (inne programy zapisywały na dysku)”. Niżej jedna linia na krok: „wykonano” z liczbą plików, „pominięto” albo „błąd” z powodem.

Wynik: `Executed`, gdy żaden krok nie ma błędu i nic nie zostało w tle; błąd kroku = `Failed` z listą (pozostałe kroki i tak się wykonują); DISM po limicie albo „Zatrzymaj” między krokami = `NotConfirmed`. Pominięcia nie psują wyniku.

Nie rusza: Kosza, folderu Pobrane, punktów przywracania, zrzutów pamięci (`*.dmp`, `Minidump`), Windows.old (osobna pozycja).

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457, pl-PL), 2026-10-22: czyszczenie plików tymczasowych, Optymalizacji dostarczania, pobranych aktualizacji, magazynu składników i miniatur konta.
- `/StartComponentCleanup` i `/ResetBase` (z `/ResetBase` zainstalowanych aktualizacji nie da się odinstalować): https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/clean-up-the-winsxs-folder (dostęp 2026-10-23, MS Learn).
- `Delete-DeliveryOptimizationCache`: https://learn.microsoft.com/en-us/powershell/module/deliveryoptimization/delete-deliveryoptimizationcache (dostęp 2026-10-23, MS Learn; strona cmdletu ma puste opisy, także `-Force` – skutek z pomiaru na VM).
- `ProfileList\<SID>\ProfileImagePath`: wartość odczytana na VM, brak osobnej strony MS dla tej wartości – dowód: test na VM.

## Wartości domyślne na świeżym 26H2
`SoftwareDistribution\Download` nie istnieje (krok 4 pominięty), pamięć Optymalizacji dostarczania bez sieci pusta, miniatury konta: 15 plików (2 × 1 MB + drobne) – odczyt 2026-10-22. „Cache and Temporary Data” magazynu składników 481 MB (Home) / 404 MB (Pro) odczytano po wcześniejszych przebiegach DISM w tym samym pomiarze, nie na czystej VM (patrz „Obserwacja skutku”).

## Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Skutek pokazują liczniki plików (usunięte, za młode, w użyciu), kod wyjścia DISM, stan usług po przywróceniu i wolne miejsce przed/po. Usuniętych plików nie da się przywrócić (to pliki tymczasowe i pamięci podręczne, które Windows odtwarza).

## Ryzyka i ostrzeżenia
- `risk=safe`: pliki tymczasowe tylko starsze niż 24 h, ale pobrane aktualizacje i pamięci podręczne w całości (bez względu na wiek) oraz składniki zastąpione nowszymi; ustawień nie zmienia.
- Czas: zwykle poniżej 1 min na VM (DISM ok. 12 s); limit czekania na DISM 20 min, po nim DISM pracuje dalej w tle.
- „Zatrzymaj” działa tylko między krokami.
- Na czas kroku 4 usługi `wuauserv` i `bits` są zatrzymane; aktualizacja pobierana w tej chwili może pobrać się od nowa (niezmierzone).
- Bez `/ResetBase`, czyli bez skutku, który MS opisuje dla `/ResetBase` („All existing update packages can't be uninstalled after this command is completed”); sama `/StartComponentCleanup` według MS usuwa poprzednie wersje zaktualizowanych składników od razu, bez 30-dniowej karencji zadania Harmonogramu.
- Znane ograniczenie: między sprawdzeniem podfolderu a odczytaniem jego zawartości zostaje wąskie okno; podmiana w tym oknie daje najwyżej zawyżone liczniki, a usunięcia poza czyszczonym folderem blokuje kontrola ścieżki końcowej każdego elementu.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro, bez sieci: 2026-10-23 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Dwa przypadki: `repair-disk-cleanup` (program na koncie zalogowanego użytkownika) i `repair-disk-cleanup-admin` (program na innym koncie administratora; kroki konta dotyczą wtedy zalogowanego użytkownika, nie konta programu).
- Szczegóły z 2026-10-23, Home i Pro: `Executed`. Niezależny odczyt potwierdził, że zniknęły pliki sprzed 2 dni, stary podfolder, pliki w `Download` i testowa miniatura. Zostały świeże pliki, plik `iconcache_*` i plik w folderze za dowiązaniem, które usunięto jako sam link. Usługi działające przed testem działały dalej, a `dism.exe` już nie działał.
- Czas: pierwszy przebieg 20–54 s (DISM 17 s), drugi, z już wyczyszczonym magazynem, 3–9 s.
- We wszystkich przebiegach z 2026-10-23 program napisał, że zwolnionego miejsca nie da się uczciwie podać: wolne miejsce na C: spadło w trakcie o 1–120 MB (VM tuż po starcie, pliki testowe po kilka KB).

## Obserwacja skutku
Metoda: osobny pomiar każdego kroku na VM: przygotowany zestaw plików, wolne miejsce na C: i rozmiary folderów przed i po, `/AnalyzeComponentStore` przed i po.
- **Home** (build 26300.9457), 2026-10-22: stare pliki tymczasowe usunięte, świeży i otwarty zostają, dowiązanie usunięte jako link, plik w jego celu nietknięty. `Delete-DeliveryOptimizationCache -Force` z pamięcią 5,16 GB / 4 zadania: 0,3 s, folder −28,6 MB, zadania w toku zostają. `SoftwareDistribution\Download`: 255 MB / 8 plików usunięte przy zatrzymanych `wuauserv` i `bits`. `StartComponentCleanup`: kod 0 w 12,1 s, +449 MB („Cache and Temporary Data” 481 MB → 0). Miniatury: 15 plików usuniętych przy działającym `explorer.exe`.
- **Pro** (build 26300.9457), 2026-10-22: to samo; Optymalizacja dostarczania 5,43 GB / 7 zadań → folder −28,6 MB; `StartComponentCleanup` kod 0 w 11,7 s, +367 MB (404 MB → 0).
- Magazyn składników na czystej VM (test programu, 2026-10-23): `StartComponentCleanup` nie zwolnił mierzalnego miejsca. 449 i 367 MB zmierzono po wcześniejszych `DISM /RestoreHealth` i `/ScanHealth` – prawdopodobnie to one wytworzyły „Cache and Temporary Data” (**niezmierzone**). Ile miejsca zwalnia na używanym komputerze: **do potwierdzenia na sprzęcie**.
- Duży zysk z Optymalizacji dostarczania po zakończonych pobraniach: **do potwierdzenia na sprzęcie** (na VM Windows Update pobierał w trakcie pomiaru).
