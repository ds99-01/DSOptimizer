# disk.reserved-storage – Wyłącz rezerwę miejsca na aktualizacje

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie, z ostrzeżeniem. Mechanizm (cmdlety DISM) jest udokumentowany przez MS i działa w Windows PowerShell 5.1 na Home i Pro (VM), a stan da się odczytać enumem bez parsowania tekstu.

## Co zmienia
- Apply: `Set-WindowsReservedStorageState -State Disabled` (moduł `Dism`), potem weryfikacja `(Get-WindowsReservedStorageState).ReservedStorageState`; jeśli stan nie jest `Disabled`, skrypt kończy się błędem.
- Undo: `Set-WindowsReservedStorageState -State <Enabled|Disabled>` ze snapshotu zapisanego przez `capture` (stan przed zmianą); brak lub nieznany snapshot -> błąd bez zmiany.
- Bez `-Online`: cmdlet nie ma tego parametru (przykład w dokumentacji MS go używa, ale VM potwierdziła jego brak).
- Rejestr `ReserveManager` nie jest zapisywany ani czytany (`ShippedWithReserves` jest stałe i nie odzwierciedla stanu; wskazówka, nie MS).

## Źródła
- https://learn.microsoft.com/en-us/windows-hardware/manufacture/desktop/dism-storage-reserve?view=windows-11 – MS, dostęp 2026-10-17 (updated_at 2021-09-06): `DISM /Online /Set-ReservedStorageState /State:Enabled|Disabled`, błąd „This operation is not supported when reserved storage is in use. Please wait for any servicing operations to complete and then try again later.”
- https://learn.microsoft.com/en-us/powershell/module/dism/set-windowsreservedstoragestate?view=windowsserver2025-ps i .../get-windowsreservedstoragestate?view=windowsserver2025-ps – MS, dostęp 2026-10-17.
- https://support.microsoft.com/help/4496396/windows-10-how-reserved-storage-works – MS, dostęp 2026-10-17 (nie wspomina `ReserveManager` ani rozmiaru).
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18:
- Cmdlety `Get-/Set-WindowsReservedStorageState` dostępne w PS 5.1 na Home i Pro (moduł `Dism` 3.0), `Set-` ma parametr `State`, nie ma `-Online`.
- `Get-` zwraca `Microsoft.Dism.Commands.ReservedStorageStateObject`: `ReservedStorageState` (enum Disabled/Enabled) = **Enabled**, a także `LogLevel` (osobny enum; nie mylić z stanem).
- Po cyklu Disabled -> Enabled w `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\ReserveManager` zostaje nowa wartość `MiscPolicyInfo` (brak -> 1); `PassedPolicy` wraca do 1, pozostałe wartości bez zmian.

## Detekcja i undo
- Detekcja: `(Get-WindowsReservedStorageState).ReservedStorageState`; `Disabled` -> `Applied`, `Enabled` -> `NotApplied`; brak cmdletu -> `NotSupported`; nieznana wartość -> błąd (kod 1, wynik `Unknown`, nigdy fałszywe `Applied`). Nie parsujemy wyjścia `DISM.exe` (tekst).
- Błąd „reserved storage is in use” (oczekująca aktualizacja): cmdlet rzuca błąd, skrypt kończy się kodem 1 z komunikatem MS, detekcja dalej mówi prawdę (`NotApplied`), a silnik wycofuje zmianę. Undo jest idempotentne: gdy stan już zgadza się ze snapshotem, kończy się kodem 0 bez wywołania `Set-` (które też by się nie powiodło). Dzięki temu wynik to `FailedRolledBack` (wpis w historii zmian `Aborted`), a nie `FailedRollbackIncomplete` z aktywnym wpisem. Wynik silnika jest wnioskiem z kodu i nie ma osobnego testu; skrypt undo sprawdza test jednostkowy bez prawdziwego polecenia.
- `capture` zapisuje `ReservedStorageState` (nie `LogLevel`). Undo przywraca ten stan, a gdy stan już się zgadza, nic nie robi.
- **Co zostaje po undo:** wartość `MiscPolicyInfo` w `ReserveManager`, której przed zmianą nie było. Miejsce zwolnione po wyłączeniu może być widoczne dopiero po zakończeniu serwisowania, a po ponownym włączeniu rezerwa może pojawić się dopiero po kolejnej aktualizacji (wskazówka).

## Ryzyka i ostrzeżenia
- `risk=caution`.
- Ostrzeżenie w katalogu: „Przy małej ilości wolnego miejsca aktualizacje mogą częściej kończyć się błędem.” Uwaga w katalogu: „Gdy Windows ma niedokończoną aktualizację, zmiana kończy się błędem i niczego nie zmienia.”
- Operacja jest niemożliwa w trakcie serwisowania, a `MiscPolicyInfo` zostaje po cofnięciu.
- W środowiskach zarządzanych (WSUS/ConfigMgr) rezerwa działa wg opisu MS inaczej; nie testowano.
- Restart: niewymagany (stdout cmdletów bez komunikatu o restarcie; MS nie mówi wprost, niepotwierdzone w źródłach MS).
- W rejestrze `BaseHardReserveSize` = 5 GiB i `BaseSoftReserveSize` = 1,5 GiB to wartości bazowe, nie zmierzony rozmiar rezerwy.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, Home i Pro: przed zmianą `NotApplied` (cmdlet: `Enabled`), po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Potwierdził to odczyt rejestru niezależny od cmdletu: `ReserveManager\PassedPolicy` = 1 przed zmianą, 0 po zastosowaniu, 1 po cofnięciu.
- **Nie sprawdzono:** zachowania przy prawdziwej oczekującej aktualizacji (tylko test jednostkowy, bez prawdziwego polecenia), rzeczywistego rozmiaru rezerwy i środowisk zarządzanych (WSUS/ConfigMgr).
