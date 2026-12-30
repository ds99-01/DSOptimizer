# repair.wu-reset-full – Zresetuj Windows Update i usuń blokady

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: eksperymentalne (kategoria „Naprawy”). Wszystko z `repair.wu-reset` plus eksport i usunięcie polityk Windows Update oraz przywrócenie typów startu usług WU do wartości świeżej 26H2. Na Pro komplet polityk testowych daje w Ustawieniach „Ustawieniami usługi Windows Update zarządza Twoja organizacja.” i nieaktywny przycisk, a po usunięciu klucza komunikat znika.

## Co zmienia
Kroki ponad `repair.wu-reset`:
1. Najpierw odmowa: komputer w domenie → `Refused` „Komputer jest w domenie: polityki Windows Update ustawia administrator domeny.”; nie da się tego ustalić → `Refused` „Nie udało się sprawdzić, czy komputer jest w domenie.” Nic nie jest zmieniane.
2. Kopia polityk, przed jakąkolwiek zmianą: gdy klucz `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` istnieje – `%SystemRoot%\System32\reg.exe export "<klucz>" "<backups>\wu-policies-<rrrrMMdd-HHmmss>.reg" /y` (razem z podkluczem `AU`) i sprawdzenie, że plik nie jest pusty. `<backups>` = `%ProgramData%\DSOptimizer\backups`. Nieczytelny klucz, nieudany eksport, pusty plik albo niedostępny katalog kopii → `Failed` „… polityki zostają bez zmian. Nic nie zmieniono.” Brak klucza → bez pliku, linia „Brak polityk Windows Update.”
3. Zatrzymanie usług i zmiana nazw folderów jak w `repair.wu-reset` (wszystko albo nic). Gdy ten etap się nie uda, polityki zostają, a plik `.reg` zostaje w `<backups>` (ścieżka w wyniku).
4. Usunięcie klucza polityk z podkluczami, tylko gdy kopia powstała, z odczytem zwrotnym. Błąd usunięcia albo klucz nadal jest → `Failed` (po przywróceniu usług) ze ścieżką kopii i podpowiedzią `reg import "<plik>"`.
5. Start usług jak w `repair.wu-reset`.
6. Typy startu (tylko gdy wszystko wyżej się udało): zapis poprzednich typów do `<backups>\wu-services-<rrrrMMdd-HHmmss>.txt` z podpowiedzią `sc.exe config`, potem zmiana tylko tam, gdzie typ różni się od tabeli niżej, z odczytem zwrotnym. Nieudany zapis kopii = ostrzeżenie i typy startu bez zmian; odmowa zmiany albo rozjazd odczytu = ostrzeżenie z nazwą usługi, bez porażki całości.
7. Stałe ostrzeżenie w wyniku: „Na komputerze zarządzanym przez Intune/MDM usunięte polityki mogą wrócić przy następnej synchronizacji.” (program nie wykrywa MDM).

Przebieg może zatrzymać się już po usunięciu polityk, a przed zmianą typów startu (nie było żadnego folderu do przeniesienia albo usługi nie wystartowały ponownie). Wynik to wtedy `Failed` ze zdaniami „Polityki Windows Update zostały już usunięte (kopia: <plik>; przywrócenie: reg import "<plik>").” (tylko gdy polityki były i zostały usunięte) oraz „Typy startu usług nie zostały zmienione.”

Tabela typów startu (ta sama na Home i Pro):

| Usługa | Typ startu po resecie |
|---|---|
| `wuauserv` | Manual |
| `bits` | AutomaticDelayed |
| `cryptsvc` | Automatic |
| `UsoSvc` | AutomaticDelayed |

`msiserver`, `WaaSMedicSvc` i `DoSvc` nigdy nie są zmieniane: zapis typu startu kończy się odmową 5 także dla Administratora (pomiar), a `DoSvc` ma różne wartości na Home i Pro. Wynik wspomina o którejś tylko, gdy jest wyłączona (`Disabled`). Program nie rejestruje bibliotek DLL (`regsvr32`) i nie używa modułów spoza systemu.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22: domyślne typy startu usług (Home i Pro; `DoSvc` różni się między edycjami), historia aktualizacji po resecie (Pro z siecią) oraz polityki (zapis testowy, widok Ustawień razem i osobno, `reg export`/`delete`/`import`).
- Dokumentacji MS (strony polityk Windows Update) nie sprawdzono; dowodem jest test na VM opisany niżej. Skutku polityk na samo wyszukiwanie aktualizacji (offline) nie zmierzono, więc opis nie obiecuje, że każda wartość blokuje aktualizacje.

## Wartości domyślne na świeżym 26H2
Odczyt 2026-10-22: klucz `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` – brak (Home i Pro). Typy startu: jak w tabeli wyżej (Home i Pro), `msiserver` Manual, `WaaSMedicSvc` Manual, `DoSvc` Home Manual / Pro AutomaticDelayed. `PartOfDomain` = False na obu VM.

## Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Ręczny powrót: `reg import "<backups>\wu-policies-<znacznik>.reg"` (pomiar: przywraca oba klucze 1:1) i typy startu z `wu-services-<znacznik>.txt` (`sc.exe config <nazwa> start= …`). Ścieżki obu plików są w wyniku.

## Ryzyka i ostrzeżenia
- `risk=experimental`: usuwa ustawienia blokujące albo opóźniające aktualizacje, które mógł świadomie ustawić właściciel albo inne narzędzie „optymalizujące”; kopia `.reg` w `%ProgramData%\DSOptimizer\backups`.
- Zmienia typy startu `wuauserv`, `bits`, `cryptsvc`, `UsoSvc` na wartości świeżej 26H2; poprzednie w pliku tekstowym obok kopii.
- Odmowa w domenie; na komputerze z Intune/MDM polityki mogą wrócić przy synchronizacji.
- Wszystkie ostrzeżenia `repair.wu-reset` (historia aktualizacji, chwilowe zatrzymanie usług z zależnymi, kopie folderów `.dso-*`).
- Historia aktualizacji w Ustawieniach zostanie wyczyszczona (zostać mogą tylko wpisy definicji Microsoft Defender); aktualizacje pobiorą się od nowa.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-22, Home i Pro (test zapisał 6 polityk i wyłączył `UsoSvc`): `Executed`. Kopia `.reg` zawiera zapisane polityki, klucz polityk usunięty, typy startu jak w tabeli wyżej, `wuauserv`, `bits` i `cryptsvc` działają.
- Jedna porażka w pierwszym przebiegu, Home: `bits` nie wystartował ponownie, a program zgłosił `Failed` „Nie udało się ponownie uruchomić usług: bits.” Przyczyny nie ustalono: w 5 kolejnych próbach i w 2 kolejnych przebiegach `bits` startował; do obserwacji.

## Obserwacja skutku
Metoda: test na VM: zapis 6 polityk (`WUServer`, `WUStatusServer`, `DisableWindowsUpdateAccess`, `SetDisableUXWUAccess`, `AU\NoAutoUpdate`, `AU\UseWUServer`; serwer testowy `http://dso-wsus.invalid:8530`) razem i każdej osobno, widok strony Windows Update w Ustawieniach, `reg export` / `reg delete` / `reg import` z porównaniem wartości, zmiana typu startu każdej usługi.
- **Home** (build 26300.9457), 2026-10-22: 6 polityk razem i każda osobno – brak komunikatu w Ustawieniach, „Sprawdź aktualizacje” aktywny (skutku widocznego w oknie nie ma; skutku na wyszukiwanie aktualizacji offline nie da się zmierzyć). `reg export` klucza zapisuje też `AU` (jeden plik), `reg delete` usuwa całość, `reg import` przywraca 1:1. Typ startu daje się zmienić dla `wuauserv`, `bits`, `cryptsvc`, `UsoSvc`; dla `msiserver`, `WaaSMedicSvc`, `DoSvc` odmowa 5. Reset usług i folderów jak w `repair.wu-reset`.
- **Pro** (build 26300.9457), 2026-10-22: 6 polityk razem → „Ustawieniami usługi Windows Update zarządza Twoja organizacja.” i nieaktywny przycisk; osobno komunikat i blokadę daje tylko `SetDisableUXWUAccess`, pozostałe 5 bez widocznego skutku. Po usunięciu klucza komunikat znika, `reg import` przywraca stan 1:1. Typy startu jak na Home. Reset usług i folderów oraz historia aktualizacji jak w `repair.wu-reset`.
