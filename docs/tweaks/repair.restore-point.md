# repair.restore-point – Utwórz punkt przywracania teraz

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: bezpieczne (kategoria „Naprawy”). Punkt na żądanie, tworzony tak samo jak punkty przed zmianami, działa na 26H2 Home i Pro, gdy ochrona systemu jest włączona. Bez cofnięcia.

## Co zmienia
Program wywołuje `IRestorePointService.Create("DSOptimizer – punkt ręczny")`. Na czas wywołania zeruje `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore\SystemRestorePointCreationFrequency` (24-godzinny limit), wywołuje `SystemRestore.CreateRestorePoint`, czeka (do 10 s), aż punkt pojawi się na liście, i przywraca poprzednią wartość limitu. Wyniki:
- `Created` → `Executed`: „Utworzono punkt przywracania „DSOptimizer – punkt ręczny” (<czas lokalny>).”
- `ProtectionDisabled` → `Failed`: „Ochrona systemu na dysku C: jest wyłączona – włącz ją pozycją „Ochrona systemu” w tej kategorii.” Program niczego nie włącza po cichu.
- `Failed` → `Failed` z komunikatem i kodem (`(kod N)`), gdy jest dostępny.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22: punkt utworzony przez program przed zmianą testową = `Created`; przy wyłączonej ochronie `CreateRestorePoint` zwraca „Nie można uruchomić określonej usługi, ponieważ jest ona wyłączona…”.
- Dokumentacji MS nie sprawdzono; dowodem jest test na VM opisany niżej.

## Wartości domyślne na świeżym 26H2
Ochrona systemu wyłączona (`SPP\Clients` bez wpisu), `SystemRestorePointCreationFrequency` brak (odczyt 2026-10-22, Home i Pro), więc na świeżym komputerze akcja kończy się `Failed` z odesłaniem do pozycji „Ochrona systemu”.

## Detekcja i undo
Nie dotyczy: `kind=action` nie ma detekcji ani cofnięcia. Dowodem skutku jest lista punktów (wynik `Created` jest dopiero, gdy nowy punkt jest na liście). Utworzony punkt usuwa się ręcznie w oknie „Ochrona systemu” (Konfiguruj → Usuń).

## Ryzyka i ostrzeżenia
- `risk=safe`: punkt przywracania niczego nie zmienia w systemie poza zajęciem miejsca w limicie ochrony systemu.
- Wymaga włączonej ochrony systemu na C:.
- Punkt nie obejmuje plików osobistych; Windows może usunąć najstarsze punkty, gdy skończy się przydzielone miejsce.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji. Szczegóły z 2026-10-22, Home i Pro:
- Ochrona systemu wyłączona: `Failed`, kod 1, komunikat odsyła do pozycji „Ochrona systemu”, punkt nie powstał.
- Ochrona systemu włączona: `Executed`, a punkt „DSOptimizer – punkt ręczny” jest na liście `Get-ComputerRestorePoint`.

## Obserwacja skutku
Metoda: utworzenie punktu przez program przed zmianą testową i odczyt `Get-ComputerRestorePoint` oraz `vssadmin list shadows`. Ta pozycja tworzy punkt tą samą drogą, tylko z innym opisem; ją samą sprawdza „Test VM”.
- **Home** (build 26300.9457), 2026-10-22: po włączeniu ochrony punkt powstaje i jest widoczny na liście oraz jako kopia w `vssadmin list shadows`; przy wyłączonej ochronie punktu nie da się utworzyć (Windows zgłasza wyłączoną usługę).
- **Pro** (build 26300.9457), 2026-10-22: punkt przed zmianą testową = `Created`; zachowanie przy wyłączonej ochronie jak na Home.
