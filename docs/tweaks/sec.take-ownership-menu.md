# sec.take-ownership-menu – Dodaj „Przejmij na własność” do menu kontekstowego

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Mechanizm (statyczne verby w `HKLM\SOFTWARE\Classes`, podmenu z `ExtendedSubCommandsKey`, `Extended`, `AppliesTo`) jest opisany przez MS, a **konkretną strukturę, która działa na 26H2, rozstrzygnęły VM i ręczny test z UAC** (niżej). Pozycja dodaje wyłącznie wpisy menu; sama niczego nie przejmuje. Całość w `registry[]` (API C#), bez skryptu, bez `reg.exe`, bez klucza `runas` na najwyższym poziomie.

## Co zmienia
Pod każdą z dwóch klas powłoki: `*` (pliki) i `Directory` (foldery). Wszystko REG_SZ, ścieżki w `HKLM\SOFTWARE\Classes\<Klasa>\shell\DSOptimizer.TakeOwnership` (nie `HKCR\`, bo `HKCR` to widok łączony `HKLM\Software\Classes` i `HKCU\Software\Classes`, a tweak ma `scope=machine`):

| Klucz | Wartość | Dane |
|---|---|---|
| `...\DSOptimizer.TakeOwnership` | `MUIVerb` | `Przejmij na własność` |
| `...\DSOptimizer.TakeOwnership` | `Extended` | pusty REG_SZ (pozycja tylko z Shift) |
| `...\DSOptimizer.TakeOwnership` (tylko `Directory`) | `AppliesTo` | `NOT (System.ItemPathDisplay:="C:\Windows" OR System.ItemPathDisplay:~<"C:\Windows\" OR System.ItemPathDisplay:="C:\")` |
| `...\DSOptimizer.TakeOwnership` | `ExtendedSubCommandsKey` | `<Klasa>\shell\DSOptimizer.TakeOwnership\ExtendedSubCommandsKey` (ścieżka względem HKCR, np. `*\shell\DSOptimizer.TakeOwnership\ExtendedSubCommandsKey`) |
| `...\ExtendedSubCommandsKey\Shell\runas` | `MUIVerb` | `Przejmij na własność (administrator)` |
| `...\ExtendedSubCommandsKey\Shell\runas` | `HasLUAShield` | pusty REG_SZ (tarcza UAC, tylko wizualna) |
| `...\ExtendedSubCommandsKey\Shell\runas\command` | (domyślna) | plik (`*`): `cmd.exe /c takeown /f "%1" /a && icacls "%1" /grant *S-1-5-32-544:F /c /l /q` |
| | | folder (`Directory`): `cmd.exe /c takeown /f "%1" /a /r /d Y && icacls "%1" /grant *S-1-5-32-544:F /t /c /l /q` |

- Grupa Administratorzy zawsze przez SID `S-1-5-32-544` (`*S-1-5-32-544`, gwiazdka oznacza SID w `icacls`), nigdy przez nazwę (polski Windows: „Administratorzy”).
- `runas` występuje **tylko** w podmenu własnego klucza; na najwyższym poziomie `shell\runas` nie jest ani tworzony, ani dotykany.
- `AppliesTo` jest **tylko na `Directory`**. Na `*` go nie ma, bo wykluczenie plików pod `C:\Windows` nie było testowane na VM (patrz ostrzeżenia).
- Nazwa menu (`MUIVerb`) jest w języku programu w chwili zastosowania: po polsku `Przejmij na własność` i `Przejmij na własność (administrator)` (jak w tabeli), po angielsku `Take ownership` i `Take ownership (administrator)` (pole `localized` tych 4 wpisów rejestru; tekst z tabeli tłumaczeń katalogu). Zapis przez API rejestru (Unicode), bez `reg.exe` i bez argv.
- Co robi komenda: `takeown /a` daje własność grupie Administratorzy (a nie bieżącemu użytkownikowi), `icacls /grant *S-1-5-32-544:F` dodaje tej grupie pełną kontrolę; foldery: `/r /d Y` i `/t` obejmują całe drzewo, `/c` kontynuuje po błędach, `/l` działa na dowiązaniu, a nie na jego celu, `/q` wycisza komunikaty.

## Źródła
- MS Learn, „Creating Shortcut Menu Handlers” (ms.date 2018-05-31, aktualizacja strony 2025-07-03; dostęp 2026-10-18): https://learn.microsoft.com/en-us/windows/win32/shell/context-menu-handlers
  - statyczny verb `<ProgID>\shell\<verb>` z podkluczem `command`; `Extended` (REG_SZ bez danych, verb tylko z Shift); `MUIVerb`; `HasLUAShield`; `AppliesTo` (AQS, tylko „fast properties”); menu kaskadowe z rejestru.
  - **Niespójność źródła MS:** krok 3 opisu menu kaskadowego mówi „add an `ExtendedSubCommandsKey` subkey” (sam podklucz), a we wstępie jest mowa o ponownym użyciu zestawów verbów przez „specifying the same `ExtendedSubCommandsKey`” (wartość wskazująca ścieżkę). **Rozstrzygnęła VM** (test ręczny, niżej): wartość `ExtendedSubCommandsKey` **plus** podklucz działa, a sam podklucz (dosłowny krok 3) nie tworzy podmenu.
  - MS nie twierdzi, że verb `runas` w podmenu podnosi uprawnienia; to wynik testu na VM.
- MS Learn, `ShellExecuteW`, verb `runas`: „Launches an application as Administrator. User Account Control (UAC) will prompt the user for consent”: https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shellexecutew
- MS Learn, „Merged View of HKEY_CLASSES_ROOT”: https://learn.microsoft.com/en-us/windows/win32/sysinfo/merged-view-of-hkey-classes-root
- MS Learn, `takeown` (ms.date 2025-11-04): `/a` – własność dla grupy Administratorzy; `/r`; `/d {Y|N}` tylko z `/r`: „Y – … The directory permissions are replaced with permission granting the user full control only”: https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/takeown
- MS Learn, `icacls` (ms.date 2025-06-06): SID numeryczny z gwiazdką; `/grant`, `/t`, `/c`, `/l`, `/q`: https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/icacls
- MS Learn, Advanced Query Syntax i `System.ItemPathDisplay` (do `AppliesTo`): https://learn.microsoft.com/en-us/windows/win32/search/-search-3x-advancedquerysyntax, https://learn.microsoft.com/en-us/windows/win32/properties/props-system-itempathdisplay

### Wyniki VM (Home i Pro, build 26300.9457, polski Windows)
- **(3) Kolizje (2026-10-18):** w `HKLM\SOFTWARE\Classes\{*,Directory,Drive,Folder,AllFileSystemObjects}\shell` nie ma `runas` ani `DSOptimizer.TakeOwnership` (Home i Pro).
- **(4a) Widoczność (2026-10-18):** `Shell.Application` `Verbs()` nie pokazuje pozycji z `Extended` i nie rozwija podmenu, więc **widoczności i działania podmenu nie da się sprawdzić tą drogą; rozstrzygnął je ręczny test w Explorerze.** Korzeń `C:\`: rejestracja pod `*` i `Directory` **nie** daje pozycji na `C:\` (pojawia się tylko przy `Drive` lub `Folder`).
- **(4b) `AppliesTo` (2026-10-18, tylko `Directory`):** warianty z samym `NOT ...:="C:\Windows"` wykluczają tylko sam `C:\Windows`. Wybrany wariant (ten w tabeli wyżej) wykluczył `C:\Windows`, `System32`, `C:\Windows\Temp` i `C:\`, a zostawił folder testowy. Ograniczenia: ścieżka `C:\Windows` jest stała, porównanie tekstowe; wynik dotyczy folderów, pliki pod `C:\Windows` nie były filtrowane.
- **(5) Rekurencja (2026-10-18, Home i Pro):** `takeown /f <folder> /a /r /d Y` na polskim 26H2 kończy się kodem 0, bez monitu, i obejmuje folder, plik, podfolder bez prawa listowania (`Deny ListDirectory`) i plik w nim. `icacls /setowner ... /t /c /l` zostawił plik w takim podfolderze przy poprzednim właścicielu (kod 0, ale „Odmowa dostępu”), więc do rekurencji wybrano `takeown`.
- **(6) Nazwy specjalne (2026-10-18):** spacje, polskie litery, `&`, `^`, `!`: kod 0, właściciel `S-1-5-32-544` i jawna pełna kontrola Administratorów na celu (plik albo folder i jego dziecko), bez zmian czegokolwiek innego. Nazwy z `%` (także mieszane): **kod 1, nic się nie zmienia** (`takeown`: „File or Directory not found”; mechanizm: `cmd.exe` rozwija `%...%` także w cudzysłowie – wniosek, nie odczyt).
- **Test ręczny UAC (VM Pro, 2026-10-18/19):**
  - **Sam podklucz** `ExtendedSubCommandsKey\Shell\runas` (dosłownie krok 3 MS): Explorer pokazał pozycję **bez strzałki podmenu**; kliknięcie dało komunikat „Z tym plikiem nie jest skojarzona aplikacja…” i nic się nie zmieniło, także właściciel. **Nie do użycia.**
  - **Wartość `ExtendedSubCommandsKey` + podklucz** z `Extended`, **bez `AppliesTo`** i z etykietami testowymi: strzałka podmenu widoczna, po wyborze wpisu monit UAC, po zgodzie właściciel `S-1-5-32-544` na pliku, folderze, pliku w folderze, podfolderze bez prawa listowania i pliku w nim. Jawne `(A;;FA;;;BA)` mają plik, folder i plik w folderze; podfolder bez prawa listowania ma ACL `PAI(A;OI;FA;;;BA)(A;CI;FA;;;BA)` (patrz punkt „Podmiana ACL” niżej), a plik w nim `(A;;FA;;;BA)(A;ID;FA;;;BA)`. **Ta struktura jest podstawą wpisu do katalogu.**
  - **Zakres potwierdzeń:** wykluczenie `AppliesTo` sprawdzono osobno, w pomiarze (4b) przez `Verbs()`, bez `Extended`. Dokładnie taka kombinacja, jaką zapisuje program (wartość + podklucz + `Extended` + `AppliesTo` na `Directory` + polskie etykiety), została sprawdzona kliknięciem na prawdziwej pozycji katalogu 2026-10-19, tylko na Pro (sekcja „Test VM”).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (2026-10-18): żaden z kluczy `...\shell\DSOptimizer.TakeOwnership` (ani `...\shell\runas`) nie istnieje, więc `original` każdej wartości = `<RemoveEntry>` (brak). Klucze `HKLM\SOFTWARE\Classes\*\shell` i `...\Directory\shell` istnieją na obu VM (patrz (3)).

## Detekcja i undo
- Detekcja: wszystkie wartości z `registry[]` równe docelowym -> `Applied`; brak -> `NotApplied`; część -> `Partial`. To uczciwe, bo pozycja obiecuje tylko wpisy menu; czy menu faktycznie się wyświetla i czy komenda zadziała, nie jest wykrywane (zależy od Explorera i UAC).
- Nazwa menu (`MUIVerb`) jest zapisywana w języku programu w chwili zastosowania, a detekcja uznaje obie wersje (polską i angielską, typ REG_SZ, dokładny tekst): menu zastosowane po polsku zostaje `Applied` po przełączeniu programu na angielski i odwrotnie. Inny tekst albo inny typ wartości = niezgodność. Cofnięcie usuwa wpisy jak dotąd (przywraca snapshot, niezależnie od języka).
- Undo z journala przywraca snapshot (brak wartości = usunięcie). Cofnięcie usuwa **puste klucze utworzone przez Apply** (od najgłębszego: `command`, `runas`, `Shell`, `ExtendedSubCommandsKey`, `DSOptimizer.TakeOwnership`), nigdy poniżej 2 segmentów pod hive. Klucze `*\shell` i `Directory\shell` istniały wcześniej i zostają.
- **Cudzych kluczy undo nie dotyka:** istniejący `*\shell\runas` (albo inny verb) przed apply jest ten sam po undo (test jednostkowy na atrapie rejestru). Gdy ktoś dopisał wartość do naszego klucza, klucz zostaje, a undo zgłasza ostrzeżenie „Klucz … pozostał po cofnięciu (nie jest pusty)”.
- Undo **nie cofa** zmian własności ani uprawnień zrobionych z menu: usuwa tylko pozycję menu.
- Aliasy `sec_take_ownership` i `sec_take_ownership_remove` wskazują tę samą pozycję; „usuń” w poprzedniej wersji = undo tej pozycji.

## Ryzyka i ostrzeżenia
- `risk=caution`. Ostrzeżenia w katalogu: „Użycie wpisu zdejmuje ochronę pliku. Na plikach systemowych i w WindowsApps może zepsuć aktualizacje i aplikacje.” oraz „Inne konta, także system, mogą stracić dostęp do plików. Cofnięcie nie przywraca właścicieli ani uprawnień.” Uwaga w katalogu: „Użyty na folderze obejmuje całą jego zawartość, a przy dużym folderze trwa długo.”
- Szczegóły ryzyk:
  - Zmiana własności plików systemowych może zepsuć aktualizacje i Windows Resource Protection; stanu TrustedInstaller nie da się łatwo przywrócić.
  - Cofnij usuwa tylko menu i **nie cofa** zmian własności ani uprawnień.
  - **Podmiana ACL:** na folderze, którego administrator nie może wylistować, `takeown /r /d Y` **zastępuje całą listę ACL** (VM: po komendzie SDDL podfolderu bez prawa listowania to `O:BAG:S-1-5-21-…-513D:PAI(A;OI;FA;;;BA)(A;CI;FA;;;BA)`: tylko Administratorzy, dziedziczenie wyłączone; SYSTEM i Users utracili dostęp). Przejęcie takich folderów, np. `C:\Program Files\WindowsApps`, może zepsuć aplikacje.
  - Rekurencja na dużym drzewie trwa długo.
  - Pozycja widoczna tylko z Shift w klasycznym menu („Pokaż więcej opcji”) i wymaga zgody w UAC.
  - **Ścieżka `C:\Windows` jest wpisana na stałe** w wykluczeniu (`AppliesTo`): Windows na innej literze dysku nie jest wykluczony. Wykluczenie działa tylko dla folderów; **pliki w `C:\Windows` nie są wykluczone** (ręczny test 2026-10-19 na Pro: pozycja jest na pliku; na Home nie sprawdzono).
  - **Znak `%`:** nazwy zawierające `%` kończą się błędem (kod 1) i nic nie zmieniają, bo `cmd.exe` rozwija `%...%`. Spacje, polskie litery i `& ^ !` działają.
  - Korzeń dysku (`C:\`) nie dostaje pozycji, bo wpisy są pod `*` i `Directory`, a nie pod `Drive` (VM, (4a)).
- Bez obietnic bezpieczeństwa ani wydajności.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-19 (polski Windows) i 2026-11-05 (polski i angielski Windows): struktura rejestru **Passed** na każdej wersji. Działanie z menu: tylko test ręczny.
- Szczegóły z 2026-10-19 (build 26300.9457), Home i Pro: program zapisał wszystkie wartości (`Applied`), cofnięcie usunęło oba klucze `DSOptimizer.TakeOwnership`, obcy `*\shell\runas` pozostał nietknięty, a stan końcowy był taki jak przed zmianą. Test czyta tylko rejestr.
- Program po angielsku, 2026-10-29 (polski Windows, Home i Pro) i 2026-11-05: **Passed**. Zapisane nazwy to `Take ownership` (`*` i `Directory`) i `Take ownership (administrator)`; cofnięcie usunęło oba klucze.
- Automatyczny test działania z menu: **Skipped** na każdej wersji, bo wymaga kliknięcia z klawiszem Shift w klasycznym menu Eksploratora i zgody w UAC.
- Ręczny test na VM Pro po zastosowaniu pozycji programem, 2026-10-19: plik poza `C:\Windows` i folder: podmenu i monit UAC są. Foldery `C:\Windows` i `C:\Windows\System32`: pozycji nie ma, zgodnie z wykluczeniem `AppliesTo`. Plik w `C:\Windows`: pozycja jest (znane ograniczenie: wykluczenie dotyczy tylko folderów).
- **Nie sprawdzono:** `takeown /d Y` na Windows w języku innym niż polski, nazw z `%` w menu ani rekurencji na dużych drzewach; gotową pozycję klikano tylko na Pro i tylko do okna UAC.
