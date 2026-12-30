# repair.system-protection – Ochrona systemu

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne (kategoria „Naprawy”). Na świeżej 26H2 Home i Pro ochrona systemu jest wyłączona, więc żaden punkt przywracania nie powstaje; `Enable-ComputerRestore -Drive 'C:\'` włącza ją tak samo jak okno „Ochrona systemu”, a skutek da się odczytać z rejestru. Cofnięcie wyłącza ochronę tylko wtedy, gdy włączył ją program, i nie usuwa istniejących punktów.

## Co zmienia
- Apply: `Enable-ComputerRestore -Drive 'C:\'`. Undo: `Disable-ComputerRestore -Drive 'C:\'`. Limit miejsca ustawia Windows sam (3% woluminu, ta sama wartość co przy włączeniu z okna); program nie uruchamia `vssadmin`.
- Odczyt stanu: identyfikator woluminu C: (CIM `Win32_Volume`, `DriveLetter='C:'`, `DeviceID` = `\\?\Volume{GUID}\`) i wartość REG_MULTI_SZ `{09F7EDC5-294E-4180-AF6A-FB0E6A0E9513}` w `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SPP\Clients`, widok 64-bit.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457), 2026-10-22.
- Reguła skojarzenia wpisu z woluminem C: – ochrona jest włączona, gdy któryś element wartości zawiera GUID woluminu C: z `Win32_Volume`.
- Dokumentacji MS nie sprawdzono; dowodem jest test na VM opisany niżej.

## Wartości domyślne na świeżym 26H2
Home i Pro (odczyt 2026-10-22): `SPP\Clients` bez wpisu, `vssadmin list shadowstorage` = „No items found”, `SystemRestore\DiskPercent` = 15 (stara wartość, nie odpowiada limitowi), `SystemRestorePointCreationFrequency` brak.

## Detekcja i undo
- Detect: wpis woluminu C: w `SPP\Clients` = `Applied`, brak wpisu (albo klucza/wartości) = `NotApplied`, niezależnie od tego, czy kopie (punkty) nadal istnieją. Nie da się ustalić woluminu C: albo odczytać rejestru = błąd skryptu = stan nieznany (nie `NotApplied`).
- Apply kończy się sukcesem dopiero po odczycie zwrotnym (wpis C: jest); inaczej błąd „Ochrona systemu nie została włączona…”. Już włączona = `AlreadyApplied`.
- Capture zapisuje stan sprzed zmiany (`Applied` albo `NotApplied`). Undo: snapshot `NotApplied` = `Disable-ComputerRestore`, potem odczyt zwrotny (wpisu nie ma); `Applied` = ochrona zostaje, nic się nie zmienia; brak snapshotu (brak wpisu w historii, także wpis sprzed 4.0.2) = odmowa bez zmian, bo nie wiadomo, kto włączył ochronę.

## Ryzyka i ostrzeżenia
- `risk=safe`.
- Ostrzeżenia w katalogu: „Cofnięcie wyłącza ochronę: nowe punkty nie powstaną, a z istniejących nie przywrócisz systemu (zostają na dysku).” oraz „Samo włączenie nie tworzy punktu – pierwszy powstanie przed zmianą albo po „Utwórz punkt przywracania teraz”.”
- Pełna treść pierwszego ostrzeżenia: „Wyłączenie ochrony systemu blokuje tworzenie nowych punktów przywracania i przywracanie systemu z istniejących. Istniejące punkty zostają na dysku (zajmują miejsce) i wrócą po ponownym włączeniu ochrony; usunąć je można w oknie »Ochrona systemu« (Konfiguruj → Usuń).”
- Limit miejsca ustawia Windows (3% dysku C: na zmierzonej maszynie); program go nie zmienia.
- Samo włączenie nie tworzy punktu. Wyłączenie ochrony „z kasowaniem punktów” (`vssadmin delete shadows`) to osobna, nieodwracalna operacja, której tu nie ma i której nie mierzono.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-22 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-22, Home i Pro: przed zmianą `NotApplied`, po włączeniu `Applied`, po cofnięciu `NotApplied`. Wpis woluminu C: w `SPP\Clients` pojawił się po włączeniu i zniknął po cofnięciu, a wartość końcowa była taka jak przed zmianą.

## Obserwacja skutku
Metoda: odczyt `SPP\Clients`, `vssadmin list shadowstorage` i `Get-ComputerRestorePoint` przed i po zmianie; punkt tworzony po włączeniu.
- **Home** (build 26300.9457), 2026-10-22: włączenie z okna „Ochrona systemu” (`SystemPropertiesProtection.exe` → Konfiguruj → „Włącz ochronę systemu”) i `Enable-ComputerRestore -Drive 'C:\'` (24–26 ms) dają ten sam stan: wpis w `SPP\Clients`, shadow storage powstaje przy pierwszym punkcie z limitem 2 052 367 196 B = 3,0% woluminu 68 412 239 872 B. `Disable-ComputerRestore -Drive 'C:\'` usuwa wpis, ale punkt zostaje (`Get-ComputerRestorePoint` i `vssadmin list shadows` go widzą po 3 s, 60 s i po restarcie VM); po ponownym `Enable-ComputerRestore` punkt jest znów na liście. Przy wyłączonej ochronie punktu nie da się utworzyć (WMI: usługa wyłączona).
- **Pro** (build 26300.9457), 2026-10-22: identycznie jak na Home (w dwóch przebiegach).
