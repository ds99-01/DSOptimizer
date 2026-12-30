# sec.bitlocker-decrypt-c – Wyłącz szyfrowanie BitLocker na dysku C:

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie. Blokada automatycznego szyfrowania to osobna pozycja `sec.bitlocker-prevent-auto`. Zasady działania:
- Akcja nie ma detekcji, journala ani undo. Jedyny dowód skutku to **odczyt zwrotny** `ConversionStatus` po `Decrypt`; rozjazd odczytu daje kod wyjścia ≠ 0 (`Failed`), a nie zielone `Executed`.
- `Decrypt` wraca od razu, a Windows odszyfrowuje w tle (także po restarcie), więc akcja **nie czeka** na koniec. Sukces to „odszyfrowywanie rozpoczęte lub w toku”, a nie „dysk odszyfrowany”.
- Klucze automatycznego odblokowania innych dysków (`FVE_E_AUTOUNLOCK_ENABLED`) to `Failed`; akcja ich sama nie usuwa (zmieniłoby to inne dyski, decyzja użytkownika).

## Co zmienia
- Skrypt (PowerShell 5.1) woła WMI wyłącznie przez dwie funkcje pomocnicze: `Get-DsoVolumeConversionStatus` (odczyt stanu) i `Invoke-DsoVolumeDecrypt` (odszyfrowanie). Używają one `Get-CimInstance -Namespace root\CIMV2\Security\MicrosoftVolumeEncryption -ClassName Win32_EncryptableVolume -Filter "DriveLetter='C:'"` oraz `Invoke-CimMethod` z metodą `GetConversionStatus` albo `Decrypt`. Testy jednostkowe zastępują obie funkcje, więc nie wykonują prawdziwego polecenia.
- Decyzje tylko po kodach liczbowych WMI i enumie `ConversionStatus` (0 FullyDecrypted, 1 FullyEncrypted, 2 EncryptionInProgress, 3 DecryptionInProgress, 4 EncryptionPaused, 5 DecryptionPaused), bez tekstu zależnego od języka. Procent (`EncryptionPercentage`) trafia tylko do komunikatu: MS „Always use ConversionStatus”.
- Ścieżki wyniku:
  - `ConversionStatus` = 0 przed: `Executed`, komunikat „C: nie jest zaszyfrowany – nic nie zmieniono”, `Decrypt` **nie jest wołany**.
  - 1, 2, 4: `Decrypt`, odczyt zwrotny; status po 3: `Executed` „Odszyfrowywanie C: rozpoczęte: N% zaszyfrowane. Windows kontynuuje w tle, także po restarcie.”; status po 0 (bardzo mały wolumin): `Executed` „Odszyfrowywanie C: zakończone (ConversionStatus = 0).”
  - 3, 5: `Decrypt` (MS: wznowienie), odczyt zwrotny; po 3: `Executed` „Odszyfrowywanie C: w toku: N% zaszyfrowane. …”.
  - `Decrypt` zwraca `0x80310029` (`FVE_E_AUTOUNLOCK_ENABLED`): `Failed` z komunikatem „Najpierw usuń klucze automatycznego odblokowania innych dysków (Clear-BitLockerAutoUnlock) – akcja tego nie robi”; `ClearAllAutoUnlockKeys` nie jest wołane.
  - Inny kod ≠ 0 z `Decrypt` (np. `0x80310000` `FVE_E_LOCKED_VOLUME`) albo status po `Decrypt` spoza {0, 3}: `Failed` z kodem hex albo wartością statusu.
  - Brak woluminu C: w WMI (pusty wynik): `Failed` „Nie znaleziono woluminu C: …”, nigdy `Executed`. Błąd każdego wywołania WMI (przed, `Decrypt`, po) to `Failed`, nie jest połykany. Nieznany `ConversionStatus` (> 5) albo `ReturnValue` ≠ 0 przy odczycie przed `Decrypt`: `Failed`, `Decrypt` nie jest wołany.
- Nie dotyka: rejestru, usług, innych dysków ani kluczy automatycznego odblokowania, protektorów, `manage-bde`, cmdletów modułu BitLocker.

## Źródła
- MS Learn, `Win32_EncryptableVolume.Decrypt` (namespace `Root\CIMV2\Security\MicrosoftVolumeEncryption`, ms.date 2018-05-31): https://learn.microsoft.com/en-us/windows/win32/secprov/decrypt-win32-encryptablevolume
  - „begins decryption of a fully encrypted volume, or resumes decryption of a partially encrypted volume”; „When encryption is paused or in-progress, this method reverts the encryption and begins decryption. After decryption completes, all key protectors on this volume are removed”.
  - „This method returns immediately. If the volume is already fully decrypted and no other errors exist, this method returns 0.”
  - Kody: `FVE_E_LOCKED_VOLUME` 0x80310000, `FVE_E_AUTOUNLOCK_ENABLED` 0x80310029 („keys used to automatically unlock data volumes are available. Use ClearAllAutoUnlockKeys to remove these keys”).
  - „Calling the Decrypt method leaves data unprotected.”
- MS Learn, `Win32_EncryptableVolume.GetConversionStatus` (ms.date 2018-05-31): https://learn.microsoft.com/en-us/windows/win32/secprov/getconversionstatus-win32-encryptablevolume
  - `ConversionStatus` 0–5 jak wyżej; `EncryptionPercentage` 0–100: „an encryption percentage of 0 or 100 does not necessarily indicate that the disk is fully decrypted or fully encrypted. Always use ConversionStatus”.
- MS Learn, `Disable-BitLocker` (moduł BitLocker, wskazówka, nie używamy): „removes all key protectors and begins decrypting”: https://learn.microsoft.com/en-us/powershell/module/bitlocker/disable-bitlocker

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457, 2026-10-18):
- Klasa `Win32_EncryptableVolume` (`root\CIMV2\Security\MicrosoftVolumeEncryption`, filtr `DriveLetter='C:'`) **istnieje i zwraca 1 wolumin na Home i Pro**. `GetConversionStatus` zwraca pola `ReturnValue`, `ConversionStatus`, `EncryptionPercentage`, `EncryptionFlags`, `WipingPercentage`, `WipingStatus` (typ `UInt32`; kształt taki sam na obu edycjach).
- **Odczyt z 2026-10-18:** Home `ConversionStatus` = 2 (EncryptionInProgress), `EncryptionPercentage` = 78, `ProtectionStatus` = 0 (Off), 0 protektorów; Pro `ConversionStatus` = 0 (FullyDecrypted), `EncryptionPercentage` = 0, `ProtectionStatus` = 0.
- **Test z 2026-10-19:** akcja zastała automatyczne szyfrowanie urządzenia w toku na obu edycjach: Home 6% zaszyfrowane, Pro 78% zaszyfrowane (konto lokalne). Obserwacja: w tym teście automatyczne szyfrowanie urządzenia działało na VM Home i Pro, a postęp w chwili akcji zmienia się między uruchomieniami. MS: szyfrowanie startuje w OOBE, a ochrona jest uzbrajana dopiero po zalogowaniu kontem Microsoft/Entra.

## Detekcja i undo
Brak detekcji (`kind=action`). **Brak cofnięcia** (brak journala): odszyfrowanie nie ma odwrotności w narzędziu; ponowne szyfrowanie to osobna decyzja użytkownika w Ustawieniach Windows (w tym nowe protektory klucza). Jedyny dowód skutku to odczyt zwrotny: kod wyjścia 0 tylko wtedy, gdy `ConversionStatus` po `Decrypt` to 3 albo 0.

## Ryzyka i ostrzeżenia
- `risk=caution`. Dosłownie z MS: „Calling the Decrypt method leaves data unprotected.”; po zakończeniu odszyfrowywania wszystkie protektory klucza na woluminie są usuwane.
- Ostrzeżenia w katalogu: „Odszyfrowany dysk nie chroni danych po kradzieży komputera.” oraz „DSOptimizer tego nie cofnie. Szyfrowanie włączysz ponownie w Ustawieniach Windows.” Uwagi w katalogu: „Odszyfrowywanie działa w tle, także po restarcie komputera, i może potrwać.” oraz „Windows może zaszyfrować dysk ponownie, np. gdy wymaga tego firma lub szkoła.”
- Brak cofnięcia; akcja nie czeka na koniec (postęp: kolejne uruchomienie albo Ustawienia).
- Klucze automatycznego odblokowania innych dysków (0x80310029): `Failed`, akcja ich nie usuwa. Ręcznie: `Clear-BitLockerAutoUnlock`, jeśli to świadoma decyzja.
- Bez `sec.bitlocker-prevent-auto` szyfrowanie urządzenia może ruszyć ponownie (niezmierzone; MS tego nie opisuje). Polityka firmowa lub szkolna może wymagać szyfrowania albo zaszyfrować dysk ponownie.
- Potwierdzenie w UI przed uruchomieniem; CLI nie pyta.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji, na Pro 2026-10-19 dopiero po poprawce testu (niżej).
- 2026-10-19, pierwszy przebieg (build 26300.9457): akcja rozpoczęła odszyfrowywanie na obu edycjach (`Executed`; Home 6% zaszyfrowane, Pro 78%). Na Home **Passed**, na Pro **Failed**: test wymagał na Pro statusu 0, a odczyt zwrotny dał 3. Był to błąd testu (założenie stabilnego stanu BitLockera na VM), nie akcji.
- 2026-10-19, powtórka po poprawce testu (build 26300.9457): **Passed** na Home (78% zaszyfrowane) i Pro (76%).
- **Passed** oznacza tu, że `GetConversionStatus` zwrócił `ReturnValue` 0, a `ConversionStatus` był 3 albo 0, czyli odszyfrowywanie trwa albo się skończyło.

Ścieżka zaszyfrowanego dysku: prawdziwy `Decrypt` przećwiczony na VM na OBU edycjach (Home i Pro), bo po starcie checkpointu działa tam automatyczne szyfrowanie urządzenia; własnego szyfrowania w VM nie robimy (przyjęta decyzja).

**Nie sprawdzono na VM:** dysku w pełni zaszyfrowanego (`ConversionStatus` = 1), już odszyfrowanego (0), z wstrzymanym szyfrowaniem (4) ani wznowienia odszyfrowywania (3, 5), a także kodu `0x80310029`. Końca odszyfrowania nie obserwowano (test zalicza też stan „w toku”). Wymienione stany i kod są pokryte tylko testami jednostkowymi, bez prawdziwego polecenia.
