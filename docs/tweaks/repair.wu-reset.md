# repair.wu-reset – Zresetuj Windows Update

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie (kategoria „Naprawy”). Na 26H2 Home i Pro usługi Windows Update dają się zatrzymać i przywrócić, oba foldery robocze (`SoftwareDistribution`, `catroot2`) dają się przenieść, a Windows od razu tworzy nowe. Skutek widać w Ustawieniach (historia aktualizacji wyczyszczona, aktualizacje pobierają się od nowa i instalują). Może pomóc, gdy aktualizacje stoją albo kończą się błędem przez uszkodzoną bazę lub pobrane pliki.

## Co zmienia
1. Odczyt usług `wuauserv`, `bits`, `cryptsvc`. Brak usługi = pominięta z ostrzeżeniem; brak dostępu albo błąd odczytu = `Failed` „… Nic nie zmieniono.” przed zmianami.
2. Zatrzymanie działających, limit 30 s każda: `wuauserv`, `bits` i `cryptsvc` razem z działającymi usługami zależnymi (na świeżej 26H2: `AppIDSvc` i sterownik `applockerfltr`). `UsoSvc` i `msiserver` nie są zatrzymywane, bo nie trzymają żadnego z folderów. Błąd zatrzymania = start zatrzymanych z powrotem i `Failed` „Nie udało się zatrzymać usługi <nazwa>: … Nic nie zmieniono.”
3. Zmiana nazwy `%SystemRoot%\SoftwareDistribution`, potem `%SystemRoot%\System32\catroot2` na `<folder>.dso-<rrrrMMdd-HHmmss>`. Brak folderu = krok pominięty z adnotacją (na świeżym Home `SoftwareDistribution` nie istnieje, dopóki `wuauserv` nie wystartuje). Błąd drugiego folderu = cofnięcie pierwszego, przywrócenie usług i `Failed` z nazwą blokującego folderu. Gdy nie uda się też cofnięcie, wynik mówi, pod jaką nazwą jest folder i jak przywrócić go ręcznie, oraz że kolejny reset usunie tę kopię jako starszą.
4. Start zatrzymanych usług w odwrotnej kolejności. Usługa, która nie działa po starcie = `Failed` z wpisem „nie przywrócono”.
5. Odczyt polityk (bez zmian): `WUServer`, `WUStatusServer`, `DisableWindowsUpdateAccess`, `SetDisableUXWUAccess` w `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` oraz `NoAutoUpdate`, `UseWUServer` w podkluczu `AU`. Istniejące trafiają do wyniku jako „Polityka: <nazwa> = <wartość>” z uwagą „Mogą być przyczyną problemu; usuwa je pozycja »Zresetuj Windows Update i usuń blokady« (z kopią).”
6. Odczyt zwrotny: usługi działające przed resetem działają, a kopie z tego przebiegu istnieją. Rozjazd = `Failed` z listą. Sukces = `Executed` z listą kroków, ścieżkami kopii i ostrzeżeniem o historii aktualizacji.
7. Dopiero po sukcesie: usunięcie starszych kopii obok oryginału (tylko nazwy pasujące do wzorca `<folder>.dso-rrrrMMdd-HHmmss[-N]`); zostaje jedna najnowsza. Błąd usunięcia = ostrzeżenie.

Usługi chronione przez system (`msiserver`, `WaaSMedicSvc`, `DoSvc`) nigdy nie są zmieniane; wynik wspomina o którejś tylko, gdy jest wyłączona (`Disabled`).

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22 (Home bez sieci, Pro z siecią): zatrzymanie usług i przeniesienie folderów, `catroot2` razem z usługami zależnymi, historia aktualizacji po resecie (z siecią tylko Pro).
- Dokumentacji MS (strony o resecie składników Windows Update) nie sprawdzono; dowodem jest test na VM opisany niżej.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-10-22 (Home i Pro): `wuauserv` Manual, `bits` AutomaticDelayed, `cryptsvc` Automatic, `UsoSvc` AutomaticDelayed, `msiserver` Manual, `WaaSMedicSvc` Manual; `DoSvc` Home Manual, Pro AutomaticDelayed. Zależne `cryptsvc`: działające `AppIDSvc` i sterownik `applockerfltr`, niedziałające `IsolationSession`, `IsoEnvBroker`. `SoftwareDistribution` na świeżym Home: brak (powstaje przy starcie `wuauserv`), na Pro jest. Polityk Windows Update: brak klucza.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. Ślad: plik logu i wynik z listą kroków. Stare foldery zostają jako kopie `.dso-*` (ścieżki w wyniku), więc ręczny powrót jest możliwy przy zatrzymanych usługach.

## Ryzyka i ostrzeżenia
- `risk=caution`: na kilka sekund zatrzymuje usługi Windows Update, BITS i Usługi kryptograficzne (z zależnymi); na czas resetu (ok. 1 s) AppLocker nie egzekwuje reguł – bez znaczenia na prywatnym PC bez AppLockera.
- Historia aktualizacji w Ustawieniach zostanie wyczyszczona (zostać mogą tylko wpisy definicji Microsoft Defender); aktualizacje pobiorą się od nowa.
- Kopie folderów zostają obok oryginału (jedna najnowsza); ścieżki w wyniku.
- Polityki Windows Update tylko wypisywane, nie zmieniane (usuwa je `repair.wu-reset-full`).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-22, Home i Pro: `Executed`. Usługi `wuauserv`, `bits`, `cryptsvc` i zależne wróciły do stanu sprzed resetu, foldery dostały nazwy `.dso-<znacznik>`, a starsza kopia, przygotowana przez test, została usunięta.

## Obserwacja skutku
Metoda: test na VM: zatrzymanie usług, sprawdzenie, które procesy trzymają oba foldery, zmiana nazw folderów, odczyt plików po starcie usług, historia aktualizacji z API i ze strony Ustawień.
- **Home** (build 26300.9457, bez sieci), 2026-10-22: `cryptsvc` zatrzymuje się tylko razem z działającymi `AppIDSvc` i `applockerfltr`; wszystkie trzy w ok. 0,5 s, potem `catroot2` daje się przenieść. Po starcie usług nowy `catroot2` jest od razu, a wszystkie usługi wracają do stanu sprzed. Historia bez sieci: pusta przed i po.
- **Pro** (build 26300.9457), 2026-10-22: zatrzymanie i przeniesienie jak Home; nowy `SoftwareDistribution` jest od razu po starcie `wuauserv`. Z siecią: przed resetem 2 wpisy historii (sterownik + definicje Defendera); po resecie API historii zwraca 0, w Ustawieniach znika wpis sterownika, zostaje „Aktualizacje definicji (1)”. Po podłączeniu sieci Windows Update sam zainstalował 2 aktualizacje, strona Windows Update bez błędu.
