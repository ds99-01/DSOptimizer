# ux.classic-context-menu – Przywróć klasyczne menu prawego przycisku myszy

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Test na VM 26H2 (Home i Pro) pokazał realny skutek. Brak dokumentacji MS dla tych kluczy w naszym źródle, dowód: test na VM (obserwacja niżej). Od wersji 4.0.9 pozycja zapisuje dwa klucze, bo nowsze menu Windows 11 nie reaguje na sam pierwszy. Pozycja jest ręczna: `suggested=false`.

## Co zmienia
- `HKCU\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32`, **wartość domyślna** (pusta nazwa), **String** (REG_SZ), pusty ciąg; `scope=user` (hive zalogowanego użytkownika, nie konta Administratora).
- `HKCU\Software\Classes\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}\InprocServer32`, tak samo: **wartość domyślna**, **String**, pusty ciąg. Ten klucz działa na komputerach z nowszym menu Windows 11. Wersje do 4.0.8 zapisywały tylko pierwszy klucz.
- Na świeżym 26H2 nie ma ani kluczy `{86ca…}` i `{51668040…}`, ani ich podkluczy `InprocServer32`. Apply tworzy wszystkie, undo usuwa wszystkie (silnik zapisuje w snapshocie dla każdego wpisu najwyższy brakujący klucz i po przywróceniu brakującej wartości kasuje puste klucze od `InprocServer32` w górę do klucza z identyfikatorem).
- Apply nie restartuje Eksploratora. Menu zmienia się po restarcie Eksploratora: użyj akcji `tools.restart-explorer` albo zaloguj się ponownie.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457): zapis i cofnięcie przez API rejestru (.NET `RegistryKey`), obserwacja okna menu.
- Test na VM 26H2 z nowszym menu Windows 11, 2026-12-28 (Pro, build 26300.10251): porównanie pierwszego klucza, drugiego i obu razem (sekcja „Obserwacja skutku”).
- Drugi klucz: kod WinUtil, `functions/private/Set-WinUtilClassicContextMenu.ps1`, od 2026-11-18 (https://github.com/ChrisTitusTech/winutil/pull/5253, dostęp 2026-12-27). Przejęty jest sam identyfikator klucza, nie kod.
- https://blogs.windows.com/windowsdeveloper/2021/07/19/extending-the-context-menu-and-share-dialog-in-windows-11/ – Microsoft, 2021-07-19, dostęp 2026-10-20: „Show more options” otwiera menu z Windows 10. Wpis nie opisuje trwałego przywrócenia tego menu.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: `HKU\<SID>\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}` **brak klucza**, `...\InprocServer32` **brak klucza** (Home i Pro identycznie).
Odczyt z 2026-12-27/28: `...\CLSID\{51668040-5e31-4023-bbe3-149163bd80f1}` **brak klucza** (Pro, buildy 26300.9457 i 26300.10251; Home, build 26300.10251).

## Detekcja i undo
- Detekcja: wartość domyślna `InprocServer32` = pusty REG_SZ w obu miejscach -> `Applied`; tylko w jednym -> `Partial`; brak kluczy lub inne wartości -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = usunięcie wartości, a potem kluczy utworzonych przez apply); `original` = `<RemoveEntry>` to tylko fallback. Klucz, który istniał przed zmianą, zostaje. Jeśli drugi klucz był na komputerze już wcześniej (np. z innego narzędzia), „Cofnij” go zostawia, więc na nowszym menu Windows 11 klasyczne menu może pozostać.
- Po aktualizacji z wersji do 4.0.8 zastosowana pozycja ma stan `Partial`. Ponowne zastosowanie dopisuje drugi klucz i jego stan sprzed zmiany do tego samego wpisu journala, a undo usuwa oba klucze. Undo bez ponownego zastosowania też przywraca stan sprzed pierwszej zmiany. Sprawdzają to testy silnika z rejestrem w pamięci.

## Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=false`.
- Bez ostrzeżeń w katalogu. Uwaga w katalogu: „Microsoft nie opisuje tego ustawienia; test potwierdził je na pulpicie i na plikach.” Że menu zmienia się dopiero po restarcie Eksploratora, mówi pole `effectAfter` = `explorerRestart`.
- DSOptimizer sam Eksploratora nie restartuje (robi to pozycja `tools.restart-explorer`). Wpisy w HKCU przesłaniają rejestrację menu Windows 11 dla tego konta, a cofnięcie przywraca stan sprzed zmiany.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji, ale tylko dla samego klucza `{86ca…}`.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied` (pusta wartość domyślna, potwierdzona niezależnym odczytem), po cofnięciu `NotApplied`. Cofnięcie usunęło oba klucze utworzone przez apply, `{86ca…}` i `{86ca…}\InprocServer32`. HKCU konta Administratora się nie zmieniło.
- Od wersji 4.0.9 automatyczny test sprawdza oba klucze, ale takiego przebiegu **jeszcze nie wykonano**. Zmianę i cofnięcie programem 4.0.9 obserwowano osobno (niżej).

## Obserwacja skutku
Nowsze menu Windows 11 („Customize menu”, „App extensions”, bez „Show more options”) jest włączane stopniowo: dwie VM z tym samym buildem 26300.10251 miały różne menu. Dlatego pozycja zapisuje oba klucze na każdym komputerze.

- **Pro** z nowszym menu, 2026-12-28, build 26300.10251. Metoda: prawy klik na pulpicie i na pliku na pulpicie, zrzut ekranu i klasy okien, odczyt rejestru przy każdym stanie. Klucz `{86ca…}` zapisał DSOptimizer 4.0.8, klucz `{51668040…}` dopisano ręcznie. Wynik na pulpicie i na pliku taki sam: sam `{86ca…}` = dalej menu Windows 11, także po restarcie Eksploratora i po ponownym zalogowaniu; oba klucze przed restartem Eksploratora = menu Windows 11, po restarcie = klasyczne menu (`#32768`); sam `{51668040…}` po restarcie = klasyczne menu; bez kluczy = menu Windows 11.
- **Home** ze starszym menu („Pokaż więcej opcji”), 2026-12-28, build 26300.10251: sam klucz `{86ca…}` po ponownym zalogowaniu = klasyczne menu na pulpicie.
- **Pro**, 2026-12-27, build 26300.9457: po restarcie Eksploratora klasyczne menu daje sam `{86ca…}` i oba klucze razem.
- **Pro** (angielski Windows) i **Home** (polski Windows), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9, **tylko starsze menu** („Show more options” / „Pokaż więcej opcji”). Wynik na pulpicie i na pliku: menu Windows 11 → klasyczne menu → po cofnięciu znowu menu Windows 11, za każdym razem po restarcie Eksploratora. Po aktualizacji z 4.0.8 pozycja pokazuje „częściowo”, a cofnięcie i ponowne zastosowanie nie zostawiają kluczy.
- Nowszego menu nie udało się w tym przebiegu wywołać, więc zapis obu kluczy programem 4.0.9 nie był na nim sprawdzony; dowodem dla nowszego menu jest pomiar z kluczem dopisanym ręcznie (wyżej).
- Cofnięcie bez wpisu w historii przywraca menu Windows 11, ale oba puste klucze CLSID zostają w rejestrze.
- Nie sprawdzono obu kluczy na Home z nowszym menu.

Wcześniejsze obserwacje (sam klucz `{86ca…}`):
- **Home** i **Pro**, 2026-10-21. Metoda: prawy klik na pulpicie po restarcie Eksploratora, odczyt klasy otwartego okna menu. Wynik ten sam na obu: z kluczem otwiera się okno klasy `#32768` (klasyczne menu Win32), bez klucza `Microsoft.UI.Content.PopupWindowSiteBridge` (menu Windows 11). Po cofnięciu i restarcie Eksploratora wraca menu Windows 11.
- **Pro** i **Home**, 2026-11-01, build 26300.9457. Metoda: prawy klik na pliku `.txt` na pulpicie i w oknie Eksploratora (folder w Dokumentach) po restarcie Eksploratora, odczyt klas nowych okien i zrzuty ekranu. Wynik ten sam na obu: przed zmianą menu Windows 11, z kluczem klasyczne menu. Powrót menu Windows 11 po cofnięciu sprawdzono w tym pomiarze tylko na Pro, na pliku na pulpicie. Nie sprawdzono prawego kliknięcia na pustym miejscu w folderze ani na folderze.
