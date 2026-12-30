# DSOptimizer glossary (Polish → English)

This is the single source of truth for terms in the English interface of DSOptimizer. Polish stays the source
language: every English text is a translation of a Polish original, and the same Polish text always gets the same
English text everywhere in the program. When you add a translation that uses a term not listed here, add the term
in the same change.

How to read the tables:

- Terms are shown as they appear in the program. Values like `{0}` or `N` are placeholders.
- `code spans` mark texts whose leading or trailing spaces matter – keep them exactly.
- Entries ending with "unverified – …" have no Microsoft evidence; the note gives the best trace (checked in the Stage 5 audit, 2026-10-29).
- Windows names link to English Microsoft documentation (Microsoft Learn or Microsoft Support) as evidence.

## Style rules

1. **Plain English for everyday users.** Common IT words are fine (restore point, driver, debloat). Avoid trade
   abbreviations in the interface (write "restore point", not "RP"; "Group Policy", not "GPO"). Tool and file names
   that the user sees in Windows stay as they are (winget, SFC, DISM, MSI, SHA256, BitLocker).
2. **Sentence case** in titles, labels, buttons, menu items and column headers: only the first word and proper
   nouns are capitalized ("Change history", "Save report", "Restore point"). Windows feature names keep their own
   capitalization (Device Manager, System Protection).
   Source: [Microsoft Style Guide – Capitalization](https://learn.microsoft.com/en-us/style-guide/capitalization).
3. **No "please".** Messages state what happened and what to do: "Try again in a moment.", not "Please try again".
   Source: [Microsoft Style Guide – please](https://learn.microsoft.com/en-us/style-guide/a-z-word-list-term-collections/p/please).
4. **Impersonal, short failure messages with contractions:** "Couldn't save the selected language: {0}", not
   "We couldn't…" and not "Failed to…". Use contractions consistently and never mix them with the spelled-out
   form in the interface (always "couldn't", "can't", "isn't", "doesn't").
   Source: [Microsoft Style Guide – Use contractions](https://learn.microsoft.com/en-us/style-guide/word-choice/use-contractions).
5. **Dashes and punctuation follow the Polish original.** Use the en dash with spaces " – " exactly where the
   Polish text has it, and nowhere else. Leading and trailing whitespace of the English text must match the Polish
   text character for character (the translation table check compares them). Keep "…" (one character) where Polish
   has it. Keep the "›" path separator in "Settings › Windows Update" paths and "→" in "Repairs and tools → Repair winget".
6. **Quotation marks.** Polish „…” becomes straight double quotes "…" in English (same as the existing command-line
   texts).
7. **Spelling: US English** (Minimize, color, optimize), matching Windows names and Microsoft documentation. Dates and
   numbers use the British format (28/10/2026, decimal point) – that is handled by the program's culture setting,
   not by the translation. Exception: the Specification (screen and report) shows dates as ISO `yyyy-MM-dd` in both
   languages, like the report file name.
8. **Numbers and plurals:** "0 items", "1 item", "2 items" – the number always comes first, the noun is plural for
   everything except 1.
9. **Windows names exactly as in English Windows 11.** Check the evidence column below; do not invent new names for
   Windows features.
10. **"Computer", not "PC" or "device"**, in the program's own sentences ("Restart the computer").
11. **"Sign in" / "signed-in account"**, not "log in" / "logged-in", for Windows accounts.
12. **Checkboxes:** "checkbox" (one word); "select" and "clear" for checking and unchecking.
    Source: [Microsoft Style Guide – check, checkbox, check mark](https://learn.microsoft.com/en-us/style-guide/a-z-word-list-term-collections/c/check-checkbox-check-mark).
13. **No serial comma** ("registry, service or script"), as in the current tables; keep it that way in new texts.

## Key decisions

- **"pozycja" = item.** One entry in a list: a setting, an action, a panel, or an app on the install list. "Item" is
  neutral for all kinds, plain for everyday users and already used in the English README. "Tweak" stays a technical
  word (`kind=tweak` in the catalog and command-line help); the interface does not use it, because the Polish
  interface does not use "tweak" either – it says "ustawienie" (setting).
- **"seria" = batch.** Several selected items run one after another from one "Apply (N)", "Undo (N)", "Remove (N)"
  or "Install (N)" click. "Batch" is plain and short; "queue" suggests waiting, "series" sounds unnatural.
- **"ostrzeżenie" = warning, "uwaga" = note** (texts of an item). A warning names real harm and has a triangle; a note is
  plain information. In item texts and their documents the two are never swapped.
- **"Szczegóły techniczne" = Technical details.**
- **"Wymagany restart." = Restart required.** "Restart" (not "reboot") as in Windows.
- **"Uruchom ponownie teraz" = Restart now** – one shared text for restarting the program (language change) and the
  computer (batch result window); the restart banner button is "Uruchom ponownie" = Restart (`MainWindow.xaml:455`). It is already used for the program restart in the language settings.
- **States vs results.** The state of an item ("Zastosowane") and the result of an operation ("Zastosowano") both
  become "Applied" – English has no such distinction and both read correctly in context.
- **"Dziennik" = Log.** The on-screen log panel; the file on disk is the "log file".
- **"Ustawienia" = Settings** both for the program's own page and for the Windows Settings app (same Polish word,
  one English word). Where it is unclear, the sentence names the app: "Open Settings › Windows Update."

## Pages and menu

| Polski | English | Notes/source |
|---|---|---|
| Prywatność i AI | Privacy and AI | Category; English README |
| Wydajność | Performance | Category; English README |
| Dysk i system plików | Disk and file system | Category; English README |
| Sieć i LAN | Network and LAN | Category; LAN is a common word, kept |
| Bezpieczeństwo i szyfrowanie | Security and encryption | Category; English README |
| Eksplorator i wygoda | Explorer and convenience | Category; English README. Short form of File Explorer, kept as in Polish |
| Panele systemowe | System panels | Category; English README |
| Naprawy | Repairs | Category and log component; English README |
| Narzędzia | Tools | Category; English README |
| Naprawy i narzędzia | Repairs and tools | Page combining the Repairs, Tools and System panels categories as sections |
| Start, wyszukiwanie i Widżety | Start, search and Widgets | Group in the Privacy and AI category |
| Reklamy i sugestie | Ads and suggestions | Group in the Privacy and AI category |
| Telemetria i diagnostyka | Telemetry and diagnostics | Group in the Privacy and AI category |
| Funkcje AI | AI features | Group in the Privacy and AI category |
| Specyfikacja | Specification | Page and log component; English README |
| Przygotowanie | Preparation | Page and log component; English README. Not the same text as "Przygotowanie…" (see Concepts) |
| Aplikacje | Apps | Page; English README |
| Instalacja | Install | Page and log component; English README |
| Historia zmian | Change history | Page; English README |
| Ustawienia | Settings | Program page and log component; also the section headers of the item list (see "Akcje" in Concepts); also the Windows Settings app (see Windows names) |
| Kategorie | Categories | Menu heading |
| Wyniki wyszukiwania | Search results | Page title during search |
| Licencje komponentów | Component licenses | Window title |
| Wesprzyj projekt | Support the project | Settings link (opens the support page for the running language) |
| Wygląd i język | Appearance and language | Settings section |
| Zmiany w systemie | System changes | Settings section |
| Motyw | Theme | Settings |
| Jasny / Ciemny / Systemowy | Light / Dark / System | Theme options |
| Język | Language | Already translated (language settings) |
| Uruchomienie | Startup | Log component name |
| Autostart | Startup apps | Page (programs started at sign-in), as "Startup apps" in Windows Settings and Task Manager. Not the same text as "Autostart (wszystkich kont)" in the RustDesk warning (the Startup folder, see Catalog) |
| Seria | Batch | Log component name; see Key decisions |

## Buttons and commands

| Polski | English | Notes/source |
|---|---|---|
| Zastosuj | Apply | Operation name; also inside sentences in quotes: "Apply" |
| Cofnij | Undo | Operation name |
| Usuń | Remove | Operation name (apps) |
| Zainstaluj | Install | Operation name |
| Uruchom | Run | Runs an action or opens a panel |
| Zastosuj (N) / Cofnij (N) / Usuń (N) / Zainstaluj (N) | Apply (N) / Undo (N) / Remove (N) / Install (N) | Batch buttons; count in brackets, no change |
| Zastosuj zaznaczone / Cofnij zaznaczone | Apply selected / Undo selected | |
| Usuń zaznaczone / Zainstaluj zaznaczone | Remove selected / Install selected | |
| Uruchom ponownie teraz | Restart now | Shared for program and computer restart; already translated |
| Uruchom ponownie | Restart | |
| Zatrzymaj po tym kroku | Stop after this step | Long repair window |
| Zatrzymam po bieżącym kroku… | Stopping after the current step… | |
| Zatrzymaj po tej aplikacji | Stop after this app | Install batch |
| Zatrzymam po bieżącej aplikacji… | Stopping after the current app… | |
| Zatrzymaj / Zatrzymywanie… | Stop / Stopping… | |
| Anuluj | Cancel | |
| Zamknij | Close | |
| Minimalizuj | Minimize | US spelling (Style rule 7) |
| Maksymalizuj / Przywróć | Maximize / Restore down | Window caption buttons (tooltip and screen reader name). [Window Management – Title bar controls](https://learn.microsoft.com/en-us/windows/win32/uxguide/win-window-mgt) ("Maximize/Restore down"); sentence case per Style rule 2. |
| Kopiuj ścieżkę / Kopiuj cały dziennik / Otwórz lokalizację pliku | Copy path / Copy entire log / Open file location | Log panel context menu and link buttons |
| Zapisz kopię… | Save a copy… | Log panel button next to a file in the program folder; opens the "Save As" window |
| Wyczyść (Esc) / Wyczyść wyszukiwanie | Clear (Esc) / Clear search | Search box clear button (tooltip / screen reader name) |
| Kopiuj / Kopiuj wszystko / Kopiuj wynik | Copy / Copy all / Copy result | |
| Zapisz raport | Save report | Specification page |
| Zapisz jako (okno Windows) | Save As | Windows file dialog title, set by Windows. unverified – title of the common Save dialog in English Windows 11 |
| Odśwież | Refresh | One label for the refresh button on every page |
| Odznacz wszystko | Clear selection | "Clear" per Style rule 12 |
| Pokaż wszystkie / Pokaż które | Show all / Show which ones | "Show which ones" = restart banner link to Change history |
| Pokaż / Pokaż zaznaczone | Show / Show selected | List filter label; link in the series bar |
| Tak, kontynuuj | Yes, continue | |
| Szukaj / Szukaj też w winget | Search / Also search winget | |
| Przejdź do: {0} | Go to: {0} | E.g. "Go to: Apps", "Go to: Repair winget" |
| Otwórz w Eksploratorze | Open in File Explorer | |
| Otwórz Windows Update | Open Windows Update | Prep page link |
| Otwórz aktualizacje opcjonalne | Open optional updates | Prep page link; lower case "optional updates" mid-phrase |

## States and results

| Polski | English | Notes/source |
|---|---|---|
| Zastosowane | Applied | Item state (`Applied`) |
| Niezastosowane | Not applied | Item state (`NotApplied`) |
| Częściowo | Partially applied | Item state (`Partial`); "Partial" alone is unclear in a list |
| Nieobsługiwane w tym systemie | Not supported on this system | State and result (`NotSupported`) |
| Nieznany (błąd detekcji) | Unknown (check failed) | Item state (`Unknown`); "check" instead of "detection" (plain English) |
| Stan nie został jeszcze sprawdzony / Sprawdzanie stanu… | Status not checked yet / Checking status… | |
| Stan | Status | Column and detail label |
| Zastosowano | Applied | Result (`Applied`); see Key decisions |
| Już zastosowane | Already applied | Result (`AlreadyApplied`) |
| Zastosowano – wymaga restartu | Applied – restart required | Result (`PendingReboot`) |
| Błąd | Error | Result (`Failed`) and log level; one Polish word = one English word |
| Błąd – zmiany wycofane | Error – changes rolled back | Result (`FailedRolledBack`) |
| Błąd – wycofanie niepełne | Error – rollback incomplete | Result (`FailedRollbackIncomplete`) |
| Cofnięto | Undone | Result (`Undone`) |
| Cofnięcie niepełne | Undo incomplete | Result (`UndoIncomplete`) |
| Cofnięto do wartości domyślnych | Undone to defaults | Result (`UndoneFromDefaults`) |
| Odmowa | Refused | Result (`Refused`): the program refused to run the step (safety check) |
| Wykonano | Done | Result (`Executed`) for actions and panels |
| Pominięto | Skipped | Result (`Skipped`) |
| Usunięto | Removed | Result (`Removed`) |
| Zainstalowano / Już zainstalowane | Installed / Already installed | Results (`Installed`, `AlreadyInstalled`) |
| Zainstalowano (zgłoszone przez winget) | Installed (reported by winget) | Result (`InstalledUnverified`) |
| Nie potwierdzono | Not confirmed | Result (`NotConfirmed`); also as a prefix: `Nie potwierdzono – ` → `Not confirmed – ` |
| Nie wykonano | Not done | History state and prefix of install failures: `Nie wykonano – ` → `Not done – `. Checked in Stage 5 before every reason (38 entries); own program term, not a Windows name. |
| Zastosowana / Cofnięta / Przerwana | Applied / Undone / Interrupted | Change history row states; the filter stays "Aktywne" = Active, because it also covers waiting for restart, installed and removed |
| Usunięta / Zainstalowana | Removed / Installed | Change history row states (apps) |
| Czeka na restart | Waiting for restart | Same words in the item row, the details panel and the change history |
| W toku / w toku | In progress / in progress | |
| Zakończono / Zakończono z błędem | Finished / Finished with an error | |
| bezpieczne / ostrożnie / eksperymentalne | safe / caution / experimental | Risk levels, lower case because they are inserted after "Risk: " |
| Ryzyko / Ryzyko: {0} | Risk / Risk: {0} | Column header, tooltip |
| Wszystkie / Bez eksperymentalnych / Tylko bezpieczne | All / Hide experimental / Safe only | Risk filter |
| [Błąd] / [Ostrzeżenie] / [Info] | [Error] / [Warning] / [Info] | Log line levels |
| Zastosowane i sprawdzone / Cofnięte i sprawdzone / Usunięte i sprawdzone | Applied and verified / Undone and verified / Removed and verified | Batch step status; "sprawdzone/sprawdzono" = verified (read back after the change) |
| Było już zastosowane / Była już zainstalowana / Nie było już na komputerze | Was already applied / Was already installed / Was no longer on the computer | Batch step status |
| Pominięte / Pominięte – zatrzymano / zatrzymano | Skipped / Skipped – stopped / stopped | Batch step status; "Zatrzymano" (title) = Stopped |
| Utworzony / Nie powstał | Created / Not created | Restore point step status |
| Nie udało się | Failed | App removal result status (`Failed`; the removal page says this instead of "Error"); also as a prefix: `Nie udało się – ` → `Failed – ` |
| Niemożliwe | Not possible | "Undo" fact and detail line for app removal (removal can't be undone) |
| Zastosowanie: {0} / Cofnięcie: {0} | Apply: {0} / Undo: {0} | Change history event with a result name |
| Autostart: wyłączono {0} / Autostart: włączono {0} | Startup apps: disabled {0} / Startup apps: enabled {0} | Change history title of a Startup apps change; `{0}` = item name. Second line "Autostart" → "Startup apps" (see Pages and menu) |
| Wyłączanie rozpoczęte / Włączanie rozpoczęte / Cofanie rozpoczęte | Disabling started / Enabling started / Undo started | Change history events (Startup apps), like "Apply started" |
| Wyłączono i sprawdzono / Włączono i sprawdzono | Disabled and verified / Enabled and verified | Change history events (Startup apps); "sprawdzono" = verified |
| Nie wykonano – przywrócono poprzedni stan / Nie wykonano – poprzedniego stanu nie przywrócono | Not done – the previous state was restored / Not done – the previous state wasn't restored | Change history events (Startup apps), prefix as in "Nie wykonano" |
| Zmieniono poza programem | Changed outside the program | Change history event: the item was changed back outside DSOptimizer (for example in Task Manager) |

## Concepts

| Polski | English | Notes/source |
|---|---|---|
| pozycja | item | See Key decisions. "1 item", "2 items" |
| ustawienie (rodzaj pozycji) | setting | Item kind `tweak`; "0 of 13 settings applied". "Tweak" not used in the interface |
| akcja | action | Item kind `action` |
| kategoria | category | **Warning:** the key "{0} kategorii" is today the locative singular ("w 1 kategorii" → "in 1 category", search summary). Never bind the genitive plural ("5 kategorii" → "5 categories") to the same key – use a separate sentence |
| panel | panel | Item kind `panel` |
| aplikacja | app | Windows 11 uses "app"; "34 apps" |
| program (rodzaj aplikacji) | Program | Desktop app kind next to "Store" |
| Sklep / Aplikacja ze Sklepu | Store / Store app | Short and long app kind; in sentences "from Microsoft Store" |
| seria | batch | See Key decisions. "Anulowano serię" → "Batch canceled" |
| zmiana / aktywna zmiana | change / active change | "3 active changes" |
| Szczegóły / Szczegóły techniczne / Ukryj szczegóły techniczne | Details / Technical details / Hide technical details | |
| Dziennik | Log | On-screen log panel; see Key decisions |
| Rozwiń dziennik / Zwiń dziennik | Expand log / Collapse log | Button name of the log bar (collapsed to one line / expanded) |
| plik logu | log file | |
| Wysokość dziennika | Log height | Settings |
| Sugerowane / Sugerowana / Sugerowane do usunięcia | Suggested / Suggested / Suggested for removal | "Sugerowana" is the screen reader form for one item |
| Pełny opis | Full description | Link to the item's page in the repository docs |
| Zaznacz sugerowane | Select suggested | Przycisk dodaje do zaznaczenia widoczne sugerowane pozycje; program nie zaznacza ich sam. |
| Chronione / Pozostałe | Protected / Other | App groups |
| Wymagany restart. | Restart required. | Banner title |
| `Wymagany restart. ` | `Restart required. ` | Trailing space kept (sentence continues) |
| Wymaga restartu / Bez cofania | Requires a restart / Can't be undone | Facts under the detail panel title, shown only when they apply |
| Efekt po restarcie Eksploratora / Efekt po ponownym zalogowaniu | Takes effect after File Explorer restarts / Takes effect after you sign in again | Facts under the detail panel title, shown only when they apply |
| Zadziała po ponownym uruchomieniu. | Takes effect after a restart. | Pattern for "zadziała (dopiero) po ponownym uruchomieniu komputera" → "takes effect (only) after the computer restarts" |
| Komputer uruchomi się ponownie. Zapisz pracę w otwartych programach. | The computer will restart. Save your work in open programs. | Restart confirmation |
| Przygotowanie… | Preparing… | Progress stage, not the page name |
| Krok {0} z {1} / Dalej: {0} | Step {0} of {1} / Next: {0} | Long repair window |
| krok {0} z {1} / Aplikacja {0} z {1} | step {0} of {1} / App {0} of {1} | Batch window subtitle (lower case "step" as in Polish) |
| Zaznaczona / Zaznaczona do cofnięcia | Selected / Selected to undo | Facts under the detail panel title |
| Przebieg | Events | Change history detail section: the journal events of one entry |
| Polecenie / Gdzie / Zmiana / Cofnięcie | Command / Where / Change / Undo | Technical details labels in the confirmation window and the detail panel; "{0} na {1}" = "{0} to {1}" |
| przywraca stan sprzed zmiany | restores the state from before the change | "Undo" line in the technical details |
| usługa zatrzymana / (wartość domyślna) / {0}: usunięta | service stopped / (default value) / {0}: removed | "Where" and "Change" lines in the technical details |
| Cofanie | Undo | Confirmation window fact name (whether the change can be undone) |
| Wymagany dla {N} pozycji / Niepotrzebny | Required for {N} items / Not needed | Confirmation window "Restart" fact; "Not needed; 2 changes show after you sign in again" |
| {N} zmian widać po restarcie Eksploratora / po ponownym zalogowaniu | {N} changes show after File Explorer restarts / after you sign in again | Second part of the "Restart" fact; "{N} zmian czeka na restart Eksploratora." = "{N} changes are waiting for File Explorer to restart." in the banner and the batch result |
| Nie powstanie – ochrona systemu jest wyłączona | Won't be created – System Protection is turned off | "Restore point" fact in the confirmation window |
| Ustawienia Windows (fakt) | Windows Settings | Confirmation window fact with the notice about management by an organization; the "Microsoft Edge" fact next to it isn't translated |
| traktuje ustawienia jako narzucone przez organizację | treats the settings as managed by your organization | Fixed sentence of the program about Edge policies; the Windows notice is "niektórymi ustawieniami zarządza organizacja" (Catalog) |
| Aplikacje ze Sklepu (fakt) / z obrazu systemu | Store apps / from the Windows image | Removal confirmation fact: from which accounts the apps disappear |
| Zakres | Scope | Confirmation window fact: how many changes are for the account and how many for the whole computer |
| Przeczytaj przed zastosowaniem / Przeczytaj przed cofnięciem / Pozostałe | Read before applying / Read before undoing / Other items | Sections of the confirmation window; the "Pozostałe" app group stays "Other" |
| Ukryte przez filtr: {0} | Hidden by the filter: {0} | Note under the list |
| Skopiowano adres / Skopiowano ścieżkę | Address copied / Path copied | Log lines after copying to the clipboard |
| Nieoczekiwany błąd | Unexpected error | Log and result messages |
| journal | journal | The file behind Change history that keeps the state from before each change; a technical word kept as in the Polish engine messages ("Couldn't read the journal: {0}"). Not "change journal" (that is the NTFS USN change journal). |
| usługa / typ startu | service / startup type | Windows service in engine messages and the change preview ("Service SysMain", "startup type"), as in Services |
| Anulowano | Canceled | US spelling, as in "Batch canceled" |
| detekcja (stanu) | status check | "Detekcja … przerwana" → "Status check of … was interrupted"; same word as in "Unknown (check failed)" |
| Zaznaczono {N} pozycji | {N} items selected | Selection bar; plural rule 8 |
| Zaznacz to, co chcesz … (zmienić, zainstalować, usunąć) | Select what you want to … | Hint in the selection bar when nothing is selected; the same pattern on every page |
| pole wyboru | checkbox | |
| Nie udało się … | Couldn't … | Style rule 4 |
| nic nie zmieniono | nothing was changed | Common ending after " – " |
| Trwa inna operacja – spróbuj za chwilę. | Another operation is in progress – try again in a moment. | |
| Brak wyników / Nic nie pasuje do „{0}”. | No results / Nothing matches "{0}". | |
| konto / zalogowane konto / wszystkie konta | account / signed-in account / all accounts | Style rule 11; "bieżące konto" → signed-in account ("for the signed-in account"); "current account" only in the confirmation window when the account name is unknown ("the current account", "Applies to the current account."; the process may run as a different account than the signed-in one) |
| cały komputer | whole PC | Change history "Account" column. Exception to the "computer, not PC" rule: the column fits about 11 characters, and "whole computer" was cut to "whole comput…" next to "dso" even in a 1600 px window. |
| obraz systemu | Windows image | Store apps provisioned for new accounts, as in [Remove-AppxProvisionedPackage](https://learn.microsoft.com/en-us/powershell/module/dism/remove-appxprovisionedpackage) ("removes app packages (.appx) from a Windows image"). Not "system image": in English Windows that is a backup (System Image Recovery). |
| deinstalator / instalator | uninstaller / installer | "manufacturer's uninstaller" |
| cichy deinstalator / deinstalator producenta | silent uninstaller / manufacturer's uninstaller | Program removal mode (no window / the program's own window) |
| wersja próbna | trial version | App group detail: "Suggested for removal (trial version)" |
| próbna (wydanie DSOptimizera) / Wersja na 2027 rok | preview / 2027 edition | Version shown in the window title and About: "4.0.9 (preview 1)"; "trial version" is only for antivirus apps, a preview build doesn't expire. "2027 edition" is the line under the version number. |
| Odczyt listy: {0}, {1} | List read: {0}, {1} | Apps page subtitle: "List read: 14:05, 21 apps" |
| wydawca / producent / producent komputera | publisher / manufacturer / computer manufacturer | "producent sprzętu" → hardware manufacturer (not "maker") |
| sterownik / sterowniki chipsetu / karta graficzna | driver / chipset drivers / graphics card | "Devices without a driver" (README) |
| Numer seryjny / Producent i model | Serial number / Manufacturer and model | Specification and Prep |
| Maszyna wirtualna | Virtual machine | |
| źródło winget | winget source | "the official winget source (Microsoft)" |
| Zdalna pomoc | Remote support | Install group (RustDesk). Doesn't collide with Windows names: [Solve PC problems over a remote connection](https://support.microsoft.com/en-us/windows/solve-pc-problems-over-a-remote-connection-b077e31a-16f4-2529-1a47-21f6a9040bf3) uses Quick Assist and Windows Remote Assistance. |
| Przeglądarki | Browsers | Install group |
| Sprzęt i dyski | Hardware and disks | Install group (CPU-Z, CrystalDiskInfo, WizTree and similar) |
| Komunikatory / Multimedia / Dokumenty / Gry / Środowiska uruchomieniowe | Messaging / Multimedia / Documents / Games / Runtimes | Install groups (with Browsers, Tools, Remote support) |
| instalacja (proces) | installation | "The previous installation is still running"; also the Change history state and event: "Installation not confirmed", "Installation started"; only the page, the log component and the entry kind "App install" use "Install" |
| Pobieranie / Instalowanie / Sprawdzanie instalacji | Downloading / Installing / Verifying the installation | Install batch stages; "Pobieranie (z GitHuba)" = "Downloading (from GitHub)", "Sprawdzanie podpisu" = "Checking the signature" |
| Identyfikator winget | winget ID | Confirmation window fact; "nieprawidłowy identyfikator winget" = "invalid winget ID" |
| `Log winget: ` / `Log MSI: ` | `winget log: ` / `MSI log: ` | Log path marker after a result ("… Code 0x8A150010. winget log: C:\…"); the program recognizes both the English and the Polish marker |
| podpis wydawcy / skrót SHA256 | publisher signature / SHA256 hash | RustDesk download check ("no publisher signature", "SHA256 hash doesn't match GitHub") |
| Repozytorium GitHub / GitHub RustDesk | GitHub repository / RustDesk's GitHub | RustDesk source in the confirmation window and selection bar |
| Wymaga internetu. | Requires an internet connection. | Install selection bar and batch warning |
| Instalacja aplikacji / Usunięcie aplikacji | App install / App removal | Change history kinds |
| Działa w edycjach: {0}. | Works in editions: {0}. | "Home, Pro and Enterprise and Education" lists keep edition names unchanged |
| wykonano / pominięto – / błąd – | done / skipped – / error – | Lower case step results after the step name in long repairs ("Component store: done (…)", "Account thumbnails: skipped – …") |
| Zwolniono: {0}. | Freed: {0}. | Disk space freed by a repair; sizes "1.5 GB", "255 MB", "less than 1 MB" (decimal separator from the program's culture) |
| odczyt zwrotny | verification | Reading the state back after a change ("Verification: services are running as before the reset, …") |
| operacja serwisowania | servicing operation | DISM, SFC or cleanmgr still running ("The previous servicing operation is still in progress – …") |
| magazyn składników | component store | DISM term, as in Microsoft documentation; repair step "Component store" |
| tryb wiersza poleceń | command-line mode | README, komunikaty CLI |
| kopia (programu) | copy | „Działa już inna kopia DSOptimizera” |
| kopia (folderu) / kopia (polityk, typów startu) | copy / backup | Renamed folder copies "…\SoftwareDistribution.dso-…" are "copies"; exported `.reg` and text files are "backups" |
| polityki Windows Update / blokady aktualizacji | Windows Update policies / update blocks | Policy values under `Policies\Microsoft\Windows\WindowsUpdate` |
| Pliki tymczasowe systemu / Pliki tymczasowe konta / Pobrane aktualizacje / Miniatury konta | System temporary files / Account temporary files / Downloaded updates / Account thumbnails | Disk cleanup step names (the program's own labels) |
| program obsługi (Oczyszczania dysku) | handler | Disk Cleanup handler; the handler name "Previous Installations" is not translated |
| folder pobrań / wydanie / wydanie testowe / szkic (GitHub) | downloads folder / release / pre-release / draft release | WinUtil and RustDesk downloads; GitHub UI: "This is a pre-release", "Save draft" ([Managing releases in a repository](https://docs.github.com/en/repositories/releasing-projects-on-github/managing-releases-in-a-repository)) |
| Sprawdzenie | Check | Step name after Disk Cleanup in the Windows.old repair |
| DSOptimizer – punkt ręczny | DSOptimizer – manual restore point | Description of the restore point created on demand; shown by System Restore |
| Zresetuj Windows Update i usuń blokady | Reset Windows Update and remove blocks | Repair item title quoted in the Windows Update reset result. |
| Procesor i pamięć / Grafika, ekran i dźwięk / Dyski / Sieć / System i zabezpieczenia | Processor and memory / Graphics, display and sound / Disks / Network / System and security | Specification groups (screen and report) |
| Procesor / Pamięć / Płyta główna / Karta sieciowa / Dźwięk / Dysk {0} | Processor / Memory / Motherboard / Network adapter / Sound / Disk {0} | Specification keys; "Karta graficzna" = Graphics card |
| {0} rdzeń / {0} wątek / {0} cal | {0} core / {0} thread / {0} inch | Plural rule 8: "1 core", "8 cores", "16 threads", "27 inches" |
| {0} z {1} gniazd | {0} of {1} slots | Memory slots: "2 of 4 slots", "1 of 1 slot" |
| Wczytywanie… / brak danych / brak | Loading… / no data / none | Reading states in Specification and Preparation |
| Nie udało się odczytać / Nie wiadomo | Couldn't read / Unknown | Preparation reading states |
| Włączony / Wyłączony | On / Off | Secure Boot and BitLocker state, as Windows shows them ("Secure Boot State: On") |
| włączony / wyłączony (TPM, VBS) | enabled / disabled | "2.0, enabled", "VBS enabled, not running" (System Information: "Enabled but not running") |
| BIOS Legacy | Legacy BIOS | Firmware mode; "Not available (Legacy BIOS)" for Secure Boot |
| zdrowy / ostrzeżenie / uszkodzony / nieznany | healthy / warning / unhealthy / unknown | Disk health after "Status: ", as in Windows storage health (Healthy / Warning / Unhealthy) |
| połączona / rozłączona | connected / disconnected | Network adapter |
| zaszyfrowany / niezaszyfrowany / szyfrowanie w toku / szyfrowanie wstrzymane / ochrona włączona | encrypted / not encrypted / encryption in progress / encryption paused / protection on | BitLocker per drive (also "decryption …", "protection off") |
| Aktywowany / Nieaktywowany / Okres próbny / Wymaga aktywacji | Active / Not active / Grace period / Activation required | Windows activation state, as in Settings › System › Activation ("Active"); "Okres próbny" = license grace period. unverified – "Active"/"Not active" only in Microsoft Q&A ([5982374](https://learn.microsoft.com/en-us/answers/questions/5982374)); [Activate Windows](https://support.microsoft.com/en-us/windows/activation/activate-windows) shows the older "Windows is activated / not activated"; "Grace period" and "Activation required" are program labels for LicenseStatus values. |
| Komputer / Opcjonalne aktualizacje sterowników / Sterowniki chipsetu / Grafika / Wsparcie producenta / Urządzenia bez sterownika | Computer / Optional driver updates / Chipset drivers / Graphics / Manufacturer support / Devices without a driver | Preparation steps 1 and 3–7 (step 2 is Windows Update); English README |
| Strona sterowników {0} / Strona wsparcia {0} / Karta {0} | {0} drivers page / {0} support page / {0} card | "Intel drivers page", "Lenovo support page", "NVIDIA card" |
| Szukaj sterownika / Szukaj strony wsparcia / Szukaj w Google | Search for a driver / Search for a support page / Search Google | Preparation links |
| Urządzenia z problemem / brak sterownika / wyłączone / problem, kod {0} | Devices with a problem / no driver / disabled / problem, code {0} | Device Manager error codes 28 and 22, and any other code |
| katalog (pozycji) / katalog (na dysku) | catalog / folder | Same Polish word, two meanings: the item catalog (`--catalog`, "external catalog") vs a folder on disk ("working folder", "journal folder") |
| zmienione uprawnienia / odłożony na bok / przeniesiono | permissions changed / set aside / moved | Program folders and files with a foreign owner or ACL are renamed (`.untrusted-*`) and replaced: "… had its permissions changed, so the program set it aside and created a new one.", "… set it aside ({0}) and created a new one."; "przeniesiono" = "moved": "The change history was moved to the new program folder." |
| folder programu | program folder | `%ProgramData%\DSOptimizer` in startup and log messages |
| dowiązanie (pliku) | hard link | "the file has more than one hard link" – reason a change history or settings file wasn't moved |
| dane programu | program's data | message when the change history is lost: "The program's data was changed outside the program, …" |
| odzyskać (historię zmian) | recover | "The change history was recovered from {0}." |
| Nie można … / Brak dostępu do … / Brak uprawnień do … | Can't … / Access denied to … / No permission to … | Windows layer errors; "Błąd zapisu / odczytu / usuwania" = "Error writing / reading / deleting" |
| klucz / podklucz / drzewo kluczy | key / subkey / key tree | Registry |
| nazwy wartości | value names | Registry; "Error reading the value names of {0}: {1}" |
| pomiar Windows / nie zmierzono / plik pomiaru Windows | Windows measurement / not measured / Windows measurement file | Startup data Windows writes after sign-in (`StartupInfo`): processor time and disk reads of each startup app; "not measured" as in Task Manager's "Startup impact" column |
| chroniona / można wyłączyć / bez oceny | protected / can be disabled / not assessed | Verdict of a startup item from the program's list of known items; "protected" items get a lock and no checkbox |
| bez pliku | file missing | Startup item whose command points to a file that doesn't exist (group and row note) |
| to konto / wszystkie konta | this account / all accounts | Scope of a startup item: the signed-in account or the whole computer; Store items show "Store" |
| zmienne konta | account variables | Environment variables of the signed-in account, read from its registry hive (`Environment`, `Volatile Environment`), not from the program's process |
| zadanie startowe | startup task | Startup entry of a Store app (`windows.startupTask` in the package manifest); "Skipped package {0} while reading startup tasks" |
| skrót (plik .lnk) | shortcut | A `.lnk` file in a Startup folder; not "skrót SHA256" (= hash) |
| Pomiar Windows (nagłówek panelu) / progi Windows | Windows measurement / Windows thresholds | Startup apps details; "Wysoki/Średni/Niski (progi Windows)" = "High/Medium/Low (Windows thresholds)", the Task Manager thresholds; the number is processor time, never "boot time" |
| Kopiuj nazwę | Copy name | Startup apps details button: copies name, publisher and file, one per line |
| Wyłącz (N) / Włącz (M) / Wyłącz / Włącz | Disable (N) / Enable (M) / Disable / Enable | Startup apps selection bar and series window; window titles "Wyłącz/Włącz w autostarcie" = "Disable/Enable at startup", progress "Wyłączanie/Włączanie w autostarcie" = "Disabling/Enabling at startup" |
| Wyłączono N z M. / Włączono N z M. / Bez zmian | Disabled N of M. / Enabled N of M. / No change | Startup apps series result: counts only items whose state changed; "Bez zmian" = item was already in the target state |
| Działa od: Następnego logowania | Takes effect: At the next sign-in | Startup apps series window fact; see "od następnego logowania" |
| {0} (zalogowane konto) / Wszystkie konta na tym komputerze | {0} (signed-in account) / All accounts on this PC | Account of a startup item in the details |
| Procesor / Odczyt z dysku / Wpływ / Pomiar / Ocena / Miejsce | Processor / Disk read / Impact / Measured / Assessment / Location | Startup apps detail labels; "Ocena" = the verdict from the program's list, "Miejsce" = registry key, Startup folder or Store package |
| Polecenie: {0} / Plik: {0} / Plik: nie ustalono | Command: {0} / File: {0} / File: not determined | Startup apps technical details; "not determined" = the program couldn't work out the file (never "missing") |
| Szukaj w autostarcie / Grupy autostartu | Search startup apps / Startup app groups | Screen reader names of the search box and the group switch on the Startup apps page |
| Włączone / Wyłączone / Bez pliku (grupy) | Enabled / Disabled / File missing | Group switch above the Startup apps list; the screen reader name adds the count ("Enabled, 11"). An item whose file is missing is in "File missing" whatever its state |
| (ostatni start) | (last start) | Startup apps "Measured" value of a disabled item: the numbers come from the last startup in which it still ran |
| Źródło: {0} / Źródło: pomiar DSOptimizera | Source: {0} / Source: DSOptimizer measurement | Startup apps details: web domains of a known item's sources, or the program's own measurement when that is the only source |
| Pozycje innych kont nie są pokazywane. | Items of other accounts aren't shown. | Fixed line under the Startup apps list |
| (bez nazwy) | (no name) | Run value without a name; such a startup item is read-only |
| Wbudowana baza autostartu jest nieprawidłowa | The built-in startup apps list is invalid | Startup message when the built-in list of known startup items is damaged |
| punkt ponownej analizy | reparse point | Junction or symbolic link (Windows term) |
| potok / Job Object | pipe / Job Object | Process plumbing in Windows layer errors; "Job Object" kept as the Windows name |
| Ponowne uruchomienie programu: {0} | Restarting the program: {0} | Startup log line before the program restarts itself |
| Ostatnie sprawdzenie: {0} | Last check: {0} | Category subtitle after a status check: "Last check: 14:05" (24-hour time in both languages) |
| uruchamiane od razu po potwierdzeniu, bez cofania | run right after you confirm, can't be undone | Note next to the header of a section with actions ("Repairs run right after you confirm, can't be undone") |
| Akcje (sekcja listy) | Actions | Section header in the item list (actions and panels), next to "Ustawienia" = Settings (see Pages and menu) |
| Identyfikator / identyfikator aplikacji / identyfikator pakietu | ID / app ID / package ID | Detail panel label and command-line messages ("Invalid app ID '{0}'", "separate IDs with a comma"); `<id>` stays lower case in the syntax line |
| Administrator | Administrator | Brand bar badge: the program runs as administrator |
| {0}, użytkownik {1} | {0}, user {1} | Brand bar: "PC-1, Windows 11 Pro 26100.1, user Dawid" |
| DSOptimizer – uwaga / DSOptimizer – błąd | DSOptimizer – warning / DSOptimizer – error | Startup and error message box titles |
| Nieobsłużony wyjątek | Unhandled exception | Log lines before the error message box |
| obszar roboczy (monitora) | work area | Startup window size log lines ("the primary monitor's work area"), as in the Windows API |
| Szukaj aplikacji / Grupy aplikacji / Aplikacje do instalacji | Search apps / App groups / Apps to install | Screen reader names of the search box and lists on the Apps and Install pages |
| Grupa / Rodzaj / Wydawca / Wersja / Konto / Usuwanie / Cofanie | Group / Type / Publisher / Version / Account / Removal / Undo | Apps page detail labels; "Rodzaj" = Type (Program or Store) |
| Pakiet / Wpis odinstalowania / Tryb / Polecenie: {0} | Package / Uninstall entry / Mode / Command: {0} | Apps page technical details |
| Narzędzie producenta do resztek | Manufacturer's cleanup tool | Apps page technical details: the manufacturer's tool that removes leftovers |
| Zmiany zapisują się od razu. | Changes are saved right away. | Settings page subtitle |
| Twórz punkt przywracania przed zmianami | Create a restore point before changes | Settings checkbox |
| Aktualizacje / Sprawdzaj przy starcie / Sprawdź aktualizacje | Updates / Check at startup / Check for updates | Settings section, checkbox and button; the program only reads the latest version number and never downloads or installs anything |
| Dostępna jest nowa wersja: {0}. / Otwórz stronę wydań / Ukryj | A new version is available: {0}. / Open releases page / Hide | New-version banner; "Ukryj" hides it until the next start |
| Zastosowane ustawienia się zmieniły. / {N} pozycji nie jest już w pełni zastosowanych. / Zaznacz i pokaż | Applied settings have changed. / {N} items are no longer fully applied. / Select and show | Banner at window start: items applied earlier whose current state differs; it never names a cause |
| Masz najnowszą wersję / Dostępna wersja {0} / Nie udało się sprawdzić (brak połączenia z GitHubem / GitHub odmówił, spróbuj później / nieczytelna odpowiedź GitHuba) | You have the latest version / Version {0} is available / Couldn't check (no connection to GitHub / GitHub refused, try again later / unreadable response from GitHub) | Result lines of "Sprawdź aktualizacje" |
| Autor / Licencja / Wersja {0} | Author / License / Version {0} | "About" column in Settings |
| Otwórz github.com/… | Open github.com/… | Screen reader name of the repository link |
| grafitowy (pasek marki, menu) | graphite | Theme hint: "The brand bar and the menu stay graphite." |
| uszkodzony (plik: journal, ustawienia, baza, pliki Windows) | corrupted | [Use the System File Checker tool to repair missing or corrupted system files](https://support.microsoft.com/en-us/windows/experience/backup-recovery/use-the-system-file-checker-tool-to-repair-missing-or-corrupted-system-files); SFC/DISM result messages keep "corrupt files" / "corruption" as the tools print them; disk health "uszkodzony" stays "unhealthy" |
| zakończył się kodem {0} | ended with code {0} | One phrase for all exit codes (scripts, winget, msiexec, shutdown.exe, reg export, Disk Cleanup); not "exited" |
| Pobrano i sprawdzono | Downloaded and verified | WinUtil and RustDesk downloads; "sprawdzone" = verified |
| nie przeszedł sprawdzenia | failed the check | Downloaded file / RustDesk release |
| zakończył(o) się bez błędu | finished without errors | DISM, Delivery Optimization, package registration; not "without an error" |
| podpis innego wydawcy | signed by another publisher | RustDesk refusal reason, next to "no publisher signature" |
| Usługa … jest wyłączona (Disabled) | Service … has startup type Disabled | Not "is disabled (Disabled)" |
| dysk C: / na dysku C: | the C: drive / on the C: drive | One form in the whole program; "the C: volume" only in technical details (row "wolumin / dysk / partycja") |
| np. | for example / such as | Not "e.g." |
| z uprawnieniami administratora / jako administrator | with administrator rights / as administrator | Not "administrator permissions", not "admin" (Style rule 1) |
| pozycja (wpis w menu Windows albo w wyniku netsh) | entry | "Take ownership" entry, "End task" entry, "one entry protected by the system"; "item" only for catalog items and app-list items |
| stan częściowy (w opisach pozycji) | "Partially applied" | Refer to the Status label |

## Catalog

Rules for the texts of catalog items (title, one description, warnings, notes, technical details) and of the app
lists. The English texts follow the same copy rules as the Polish ones; the repository tests check every
translated field.

| Polski | English | Notes/source |
|---|---|---|
| Szczegóły techniczne | Technical details | Collapsed section with the `description` field and the table "Where / Change / Undo / ID" |
| Zysk niepotwierdzony – … | The benefit is unconfirmed – … | Start of the second sentence of a description when no gain was shown; the reason follows the dash |
| Według Microsoftu … / Według Windows … | According to Microsoft, … / According to Windows, … | A statement of Microsoft or a Windows label that the program doesn't confirm itself |
| Microsoft odradza tę zmianę / Microsoft nie zaleca … | Microsoft advises against this / Microsoft doesn't recommend … | Warnings; "odradza" only when the source says so directly |
| Microsoft nie opisuje … | Microsoft doesn't document … / Microsoft doesn't describe … | "document" for a setting or service, "describe" for an effect |
| Potrzebny internet. | Needs internet. | Notes; the longer "Wymaga internetu." stays "Requires an internet connection." |
| nie da się przerwać | can't be stopped | Notes and warnings of long repairs |
| Na nowej instalacji Windows … jest zwykle już wyłączony. | On a new Windows installation … is usually already off. | Notes |

- **Quoting another item.** When a text refers to another catalog item by its title (Polish „Ochrona systemu”), the
  English text quotes the English title of that item exactly, in straight double quotes. The test
  `QuotedCatalogTitles_UseEnglishTitle` compares the quote with the title in the English catalog.
- **Windows names inside catalog texts** (Settings paths, Device Manager, Computer Management, services) follow English
  Windows 11 exactly, as in the "Windows names" table below; a new Windows term goes there with its source address.
- **Identifiers stay as they are:** registry paths, service names, cmdlets, file names, `shell:::{GUID}` and `0x…`
  codes are copied character for character. Product names (titles of the install list) are not translated.
- **Limits (words, Polish / English):** `summary` 20 / 25, warning 16 / 20, note 14 / 18, `description` 40 / 50; also
  title up to 60 characters, `summary` up to 160, warning up to 140, at most 2 warnings (1 for a safe setting) and 2 notes.
- **Not in visible texts:** measurements, test machines, Windows build numbers, dates of checks and quotes from
  Microsoft – the same forbidden phrases as in Polish.
- **Warnings and notes** have no heading in the interface. A warning names only real harm (data loss, weaker protection,
  something stops working, no undo or incomplete undo, Microsoft advises against it); a note tells about time, scope or a surprise.
- **Said by the program, not by the texts:** a restart, File Explorer, signing in again, the organization notice and the
  account come from the item's data, so descriptions, warnings and notes don't repeat them.

### Catalog – system panels

Titles of the "System panels" items are the English names of the Windows windows they open, as Windows 11 shows them.
Commands, `*.msc`/`*.cpl` file names, canonical names (`Microsoft.PowerOptions`) and `shell:::{GUID}` stay unchanged.
Recurring sentences: "Otwiera panel systemowy Windows: klasyczne okno „…”" = "Opens a Windows system panel: the classic
"…" window"; "DSOptimizer nie cofa zmian zrobionych w tym oknie." = "DSOptimizer doesn't undo changes made in this window."

| Polski | English | Notes/source |
|---|---|---|
| Efekty wizualne (Opcje wydajności) | Visual effects (Performance Options) | "Visual Effects" tab of the Performance Options window (SystemPropertiesPerformance.exe); [Tips to improve PC performance in Windows](https://support.microsoft.com/en-us/windows/experience/performance-optimization/tips-to-improve-pc-performance-in-windows) ("On the Visual Effects tab…"). Window title "Performance Options": [Mitigate threats by using Windows 10 security features](https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-10/security/threat-protection/overview-of-threat-mitigations-in-windows-10) ("In **Performance Options**, select the **Data Execution Prevention** tab"). |
| Opcje zasilania | Power Options | [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names); [Automatic maintenance](https://learn.microsoft.com/en-us/windows/win32/taskschd/task-maintenence) ("Control Panel > Hardware and Sound > Power Options") |
| Połączenia sieciowe | Network Connections | `control.exe netconnections` "Displays the Network Connections folder"; [Executing Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items) |
| Zarządzanie komputerem | Computer Management | See "Windows names" |
| Panel sterowania | Control Panel | See "Windows names" |
| Właściwości: Mysz | Mouse Properties | `control.exe mouse` "Launches the Mouse Properties window"; [Executing Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items) |
| Urządzenia i drukarki | Devices and Printers | [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) (`Microsoft.DevicesAndPrinters`) |
| Programy i funkcje | Programs and Features | See "Windows names"; also [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) |
| Region | Region | Same text in both languages; [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) (`Microsoft.RegionAndLanguage` opens the Region item) |
| Zabezpieczenia i konserwacja | Security and Maintenance | [Automatic maintenance](https://learn.microsoft.com/en-us/windows/win32/taskschd/task-maintenence) ("Control Panel > System and Security > Security and Maintenance") |
| Dźwięk | Sound | Shared with the Specification key "Sound"; [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) (`Microsoft.Sound`) |
| Właściwości systemu / karta „Nazwa komputera” | System Properties / "Computer Name" tab | Tab opened by SystemPropertiesComputerName.exe ([Executing Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items)); tab label: [Join a computer to a domain](https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/manage/join-computer-to-domain) ("under the **Computer Name** tab, select **Change**"). |
| Data i godzina | Date and Time | [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) (`Microsoft.DateAndTime`) |
| Zapora Windows Defender | Windows Defender Firewall | See "Windows names" (same audit note) |
| Przywracanie systemu | System Restore | See "Windows names"; the panel opens the System Restore wizard (rstrui.exe) |
| kreator | wizard | "the System Restore wizard" |
| karta sieciowa (w Połączeniach sieciowych) | network adapter | Same as in Specification |

### Catalog – privacy, Explorer, performance

Names used in the items of "Privacy and AI", "Explorer and convenience" and "Performance". Settings paths keep the
separator of the Polish text (">"), and use the English page names exactly.

| Polski | English | Notes/source |
|---|---|---|
| Personalizacja > Pasek zadań / Personalizacja > Start / Personalizacja > Tło | Personalization > Taskbar / Personalization > Start / Personalization > Background | Settings pages; "Settings > Personalization > Background" in the Windows spotlight warning |
| Widżety | Widgets | Taskbar toggle and Win+W board |
| Prywatność > Wyszukaj | Privacy & security > Search | Settings page; the English text uses the full page name |
| Zezwalaj aplikacjom wyszukiwania na wyświetlanie wyników | Let search apps show results | Toggle on Privacy & security > Search. unverified – no Microsoft page with this label; literal match of the Polish 26H2 label; [Windows Search and privacy](https://support.microsoft.com/en-us/windows/privacy/windows-search-and-privacy) still says "Privacy & security > Search permissions" (checked 2026-10-29). |
| Rekomendacje i oferty w ustawieniach | Recommendations and offers in Settings | Privacy & security > Recommendations & offers; [Privacy settings for Recommendations & offers in Windows 11](https://support.microsoft.com/windows/807608ee-3de2-4498-8e7c-eb10d655567f) |
| Spersonalizowane oferty | Personalized offers | Replaces "Tailored experiences"; same source and [Diagnostics, feedback, and privacy in Windows](https://support.microsoft.com/en-us/windows/diagnostics-feedback-and-privacy-in-windows-28808a2b-a31b-dd73-dcd3-4559a5199319) |
| identyfikator reklamowy | advertising ID | Same source as "Recommendations and offers in Settings" |
| Pokaż powiadomienia w ustawieniach | Show notifications in Settings | Account messages in the Settings app. unverified – only [Eleven Forum](https://www.elevenforum.com/t/enable-or-disable-show-notifications-in-settings-app-in-windows-11.25835); not on [Privacy settings for Recommendations & offers](https://support.microsoft.com/windows/807608ee-3de2-4498-8e7c-eb10d655567f). |
| Uzyskaj porady i sugestie podczas korzystania z systemu Windows | Get tips and suggestions when using Windows | Checkbox under System > Notifications > Additional settings; [Notifications and Do Not Disturb in Windows](https://support.microsoft.com/help/4014934). |
| porady i propozycje aplikacji (menu Start) / sekcja „Proponowane” („Ostatnie” w nowszym menu) | tips and app suggestions / "Recommended" section ("Recent" in the newer menu) | Start menu section names "Recommended" and "Recent" (VM 26300.10251, en-US and pl-PL) |
| Windows Spotlight / W centrum uwagi Windows / Obraz | Windows spotlight / "Windows spotlight" / "Picture" | Background options in Personalization > Background; [Windows spotlight](https://learn.microsoft.com/en-us/windows/configuration/windows-spotlight/) |
| Dowiedz się więcej o tym zdjęciu | Learn about this picture | Desktop icon added by Windows spotlight. unverified – only Microsoft Q&A ([3923647](https://learn.microsoft.com/en-us/answers/questions/3923647/how-to-remove-learn-about-this-picture)). |
| zdjęcia dnia | pictures of the day | Program's own description of Windows spotlight |
| Prywatność i zabezpieczenia > Diagnostyka i opinie | Privacy & security > Diagnostics & feedback | [Diagnostics, feedback, and privacy in Windows](https://support.microsoft.com/en-us/windows/diagnostics-feedback-and-privacy-in-windows-28808a2b-a31b-dd73-dcd3-4559a5199319) |
| Częstotliwość opinii | Feedback frequency | Same source |
| dane diagnostyczne wymagane / opcjonalne | required / optional diagnostic data | Same source |
| niektórymi ustawieniami zarządza organizacja | some settings are managed by your organization | Message in Settings when a policy is set (Windows: "Some of these settings are managed by your organization"). Variant on Privacy & security > Diagnostics & feedback: "Some settings are hidden or managed by your organization." ([Diagnostics, feedback, and privacy in Windows](https://support.microsoft.com/en-us/windows/diagnostics-feedback-and-privacy-in-windows-28808a2b-a31b-dd73-dcd3-4559a5199319)). The program paraphrases the first message: [Delivery Optimization](https://support.microsoft.com/en-us/windows/deployment/updates-lifecycle/delivery-optimization-in-windows) ("Some of these settings are managed by your organization"). |
| Opcjonalne dane diagnostyczne (przełącznik) | Send optional diagnostic data | Toggle on Privacy & security > Diagnostics & feedback: [Choosing your data settings](https://learn.microsoft.com/en-us/windows-insider/data-settings) ("Check the **Send optional diagnostic data** switch"). The documents may also describe it as "the optional diagnostic data toggle". |
| Pokaż środowisko powitalne / Zaproponuj sposoby… | Show the Windows welcome experience / Suggest ways… | Old notification settings, absent in 26H2 (`privacy.welcome-experience`). First label = start of "Show the Windows welcome experience after updates and when signed in to show what's new and suggested" ([Notifications and Do Not Disturb](https://support.microsoft.com/en-us/windows/notifications-and-do-not-disturb-in-windows-feeca47f-0baf-5680-16f0-8801db1a8466)). Second: unverified – "Suggest ways to get the most out of Windows and finish setting up this device" only in Microsoft Q&A ([1464216](https://learn.microsoft.com/en-us/answers/questions/1464216)); absent in 26H2. |
| migawki (Recall) | snapshots | Recall term: [Privacy and control over your Recall experience](https://support.microsoft.com/en-us/windows/privacy/privacy-and-control-over-your-recall-experience) (page "Recall & snapshots", toggle "Save snapshots"). |
| Środowiska i telemetria połączonego użytkownika | Connected User Experiences and Telemetry | Display name of the DiagTrack service in Services |
| typ startu Wyłączony | startup type Disabled | Services; "startup type" already in Concepts |
| System > Zaawansowane | System > Advanced | Settings page (formerly For developers); [Advanced Windows Settings](https://learn.microsoft.com/en-us/windows/advanced-settings/) |
| Zakończ zadanie | End task / End Task | Taskbar menu entry "End task" ([KB5040527](https://support.microsoft.com/en-us/servicing/os/windows-11/2024/07/july-25-2024-kb5040527-os-builds-22621-3958-and-22631-3958-preview)); the toggle on Settings > System > Advanced is "End Task" ([Advanced Windows settings](https://learn.microsoft.com/en-us/windows/advanced-settings/)). |
| rozszerzenia nazw plików | file name extensions | [Common file name extensions](https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/common-file-name-extensions-in-windows) |
| ukryte pliki i foldery / chronione pliki systemowe | hidden files and folders / protected system files | [File Explorer in Windows](https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows) for hidden items. unverified – no Microsoft page with "protected system files" was checked. |
| „Ten komputer” / „Widok główny” (Eksplorator) | "This PC" / "Home" | Start folders of File Explorer; labels read from Windows 11 26H2 in English and Polish (2026-12-30) |
| „Widok zadań” (przycisk na pasku) | "Task view" | Toggle on Personalization > Taskbar; label read from Windows 11 26H2 in English and Polish (2026-12-30) |
| pole / ikona wyszukiwania (pasek zadań) | search box / icon | "Search box" is the option on Personalization > Taskbar; label read from Windows 11 26H2 in English (2026-12-30) |
| nie skonfigurowano | Not Configured | Group Policy state |
| izolacja rdzenia / integralność pamięci | Core isolation / memory integrity | Windows Security > Device security > Core isolation details; [Core isolation](https://support.microsoft.com/en-us/windows/core-isolation-e30ed737-17d8-42f3-a2a9-87521df09b78). "memory integrity" lower case mid-sentence, as in the item texts |
| plik stronicowania | paging file | Windows memory term |
| Eksplorator (restart) | File Explorer | "restarting File Explorer", "after File Explorer restarts" (see Windows names) |
| ponowne zalogowanie | sign in again | Style rule 11: "after you sign in again" |
| od następnego logowania | at the next sign-in | Style rule 11; Startup apps results: "takes effect at the next sign-in" |
| Opcje Eksploratora plików | File Explorer Options | Control Panel window, canonical name Microsoft.FolderOptions. unverified – labels read from Windows 11 26H2 in English and Polish (UI Automation, 2026-11-07). |
| Pokaż powiadomienia dostawcy synchronizacji / powiadomienia dostawcy synchronizacji | Show sync provider notifications / sync provider notifications | Checkbox in File Explorer Options. unverified – same source as "File Explorer Options". |
| ekran blokady | lock screen | Windows term; [Windows spotlight](https://learn.microsoft.com/en-us/windows/configuration/windows-spotlight/) describes spotlight on the lock screen |
| Personalizuj ekran blokady | Personalize your lock screen | List on the lock screen page in Settings ("Windows spotlight" / "Picture"). unverified – labels read from Windows 11 26H2 in English and Polish (UI Automation, 2026-11-07); the Polish label of "Picture" on this list wasn't read. |
| Pokaż powiadomienia związane z kontem | Show account-related notifications | Toggle on Personalization > Start. unverified – labels read from Windows 11 26H2 in English and Polish (UI Automation, 2026-11-07). |
| System > Powiadomienia | System > Notifications | Settings page with the notification sender list; [Notifications and Do Not Disturb in Windows](https://support.microsoft.com/help/4014934) |
| nadawca powiadomień (systemowy) / przełącznik nadawcy | notification sender / the sender's toggle | Entry in the sender list on System > Notifications |
| nadawca powiadomień z sugestiami | "Suggested" sender / suggestion notifications | System sender Windows.SystemToast.Suggested. unverified – English label read from Windows 11 26H2 (UI Automation, 2026-11-07); the Polish label wasn't read, so the Polish text describes the sender without quoting a name. |
| przypomnienia o kopii zapasowej (nadawca systemowy) | backup reminders ("Backup settings" sender) | System sender Windows.SystemToast.BackupReminder. unverified – English label read from Windows 11 26H2 (UI Automation, 2026-11-07); the Polish label wasn't read, so the Polish text describes the sender without quoting a name. |
| zwykły obraz (ekran blokady) | regular picture | Program's own description of the "Picture" option of the lock screen; the Polish text doesn't quote the option name. |
| polityki Edge | Edge policies | [Microsoft Edge - Policies](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies) |
| ustawienie zakupów (Edge) / funkcje zakupowe | the shopping setting ("Save time and money with Shopping in Microsoft Edge") / shopping features | Edge settings; [EdgeShoppingAssistantEnabled](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/edgeshoppingassistantenabled) ("shopping features such as price comparison, coupons…"). unverified – English label read from Edge (UI Automation, 2026-11-07); the Polish label wasn't read, so the Polish text describes the setting without quoting a name. |
| informacja, że ustawieniem zarządza organizacja (Edge) | "This setting is managed by your organization." | Notice next to an Edge setting controlled by a policy. unverified – English text read from Edge (UI Automation, 2026-11-07); the Polish text wasn't read, so the program paraphrases it. |
| rekomendacje i powiadomienia Edge | Edge recommendations and notifications | [ShowRecommendationsEnabled](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/showrecommendationsenabled) ("recommendations or notifications from Microsoft Edge") |
| nowa karta (Edge) | new tab page / new tab | [NewTabPageContentEnabled](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagecontentenabled) ("the new tab page") |
| kanał MSN / treści Microsoftu na nowej karcie | MSN feed / Microsoft content on the new tab page | Same source ("Microsoft content on the new tab page"); "MSN feed" is the program's own name for that content |
| domyślne kafelki witryn | default site tiles / default top site tiles | [NewTabPageHideDefaultTopSites](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/newtabpagehidedefaulttopsites) ("the default top site tiles") |
| ustawienia narzucone przez organizację (Edge) | settings managed by your organization | Program's paraphrase for settings set by a mandatory Edge device policy (edge://policy: Platform, Device, Mandatory) |
| Popraw wyniki uruchamiania i wyszukiwania | Improve Start and search results | Toggle in the privacy settings (ms-settings:privacy-general). unverified – labels read from Windows 11 26H2 in English and Polish (UI Automation, 2026-11-07). |
| Pokaż najczęściej używane aplikacje | Show most used apps | Setting on Personalization > Start. unverified – labels read from Windows 11 26H2 in English and Polish (UI Automation, 2026-11-07). |
| rozpoznawanie mowy online | online speech recognition / "Online speech recognition" | Toggle on the speech privacy page (ms-settings:privacy-speech). unverified – English heading and the Polish and English descriptions read from Windows 11 26H2 (UI Automation, 2026-11-07); the Polish heading wasn't read as a separate element, so the Polish text describes the toggle without quoting a name. |
| Niestandardowe pisanie odręczne i słownik pisania | Custom inking and typing dictionary | Toggle on the inking and typing privacy page (ms-settings:privacy-speechtyping). unverified – labels read from Windows 11 26H2 in English and Polish (UI Automation, 2026-11-07). |
| słownik niestandardowy (pisania i pisma odręcznego) | custom dictionary (typing and handwriting) | Windows description under the "Custom inking and typing dictionary" toggle ("słownik niestandardowy" / "custom dictionary"). unverified – same source. |
| ustawienia danych diagnostycznych (Edge) | diagnostic data settings ("Required diagnostic data", "Send optional diagnostic data to improve Microsoft products") | Edge settings; [DiagnosticData](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/diagnosticdata) ("required and optional diagnostic data collection"). unverified – English labels read from Edge (UI Automation, 2026-11-07); the Polish labels weren't read, so the Polish text describes the settings without quoting names. |
| opinie (Edge) / wysyłanie opinii z Edge | feedback ("Feedback") / sending feedback from Edge | Edge settings; [UserFeedbackAllowed](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/userfeedbackallowed) ("Edge Feedback"). unverified – English label read from Edge (UI Automation, 2026-11-07); the Polish label wasn't read. |
| przycisk „Czat” (Copilot w Edge) | the "Chat" button (Copilot in Edge) | Edge toolbar button; [Microsoft365CopilotChatIconEnabled](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/microsoft365copilotchaticonenabled) ("Copilot doesn't appear in the toolbar"). unverified – labels read from Edge in English and Polish (UI Automation, 2026-11-07). |
| pasek narzędzi (Edge) | toolbar | Same source ("the toolbar") |
| pasek boczny (Edge) | sidebar | [HubsSidebarEnabled](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/hubssidebarenabled) ("the Sidebar"); `privacy.edge-copilot` doesn't set this policy |
| wyszukiwanie w historii przestaje rozumieć synonimy i literówki / tylko dosłowne | history search no longer understands synonyms or typos / by exact match only | [EdgeHistoryAISearchEnabled](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/edgehistoryaisearchenabled) ("exact match (verbatim) searches in their history") |
| profil Edge zalogowany kontem Microsoft Entra | Edge profile signed in with a Microsoft Entra account | [CopilotPageContext](https://learn.microsoft.com/en-us/deployedge/microsoft-edge-policies/copilotpagecontext) ("Microsoft Entra ID profiles in Microsoft Edge") |
| funkcje AI Notatnika | Notepad's AI features / AI features in Notepad | [Manage AI features in Notepad](https://learn.microsoft.com/en-us/windows/client-management/manage-notepad) ("To disable AI features in Notepad") |
| przycisk „Narzędzia do pisania” (Notatnik) | the "Writing tools" button (Notepad) | Notepad button with AI tools. unverified – labels read from Notepad 11.2605.34.0 in English and Polish (UI Automation, 2026-11-07). |

### Catalog – app lists

Texts of `apps-bloat.json` (summary, warning, reason of a protected app) and `apps.json` (summary, warning). Titles on the
install list are product names and are not translated. Microsoft app names follow English Windows 11 and Microsoft Store;
the Polish text sometimes uses a descriptive name, the English text then uses the name the user sees in English Windows.

| Polski | English | Notes/source |
|---|---|---|
| Kalkulator / Notatnik / Zdjęcia / Aparat / Zegar | Calculator / Notepad / Photos / Camera / Clock | Inbox apps; [Policy-based removal of pre-installed Microsoft Store apps](https://support.microsoft.com/en-us/servicing/os/windows/docs/2025/08/policy-based-removal-of-pre-installed-microsoft-store-apps) (package list), [Clock app](https://support.microsoft.com/en-us/windows/apps/how-to-use-alarms-and-timers-in-the-clock-app-in-windows) |
| Odtwarzacz multimediów / Filmy i TV | Media Player / Movies & TV | Packages `Microsoft.ZuneMusic` / `Microsoft.ZuneVideo`; [Movies & TV app](https://support.microsoft.com/en-us/windows/apps/watch-movies-and-tv-shows-on-the-microsoft-movies-tv-app) |
| Narzędzie Wycinanie / Rejestrator dźwięku | Snipping Tool / Sound Recorder | [Sound Recorder app for Windows: FAQ](https://support.microsoft.com/en-us/windows/sound-recorder-app-for-windows-faq-5c208478-2141-bd07-fe1d-d6d1356c1d56) |
| Terminal Windows / Instalator aplikacji (winget) | Windows Terminal / App Installer (winget) | App Installer: see "Windows names" |
| Centrum opinii / Porady / Szybka pomoc / Pogoda | Feedback Hub / Tips / Quick Assist / Weather | Inbox apps (packages `WindowsFeedbackHub`, `Getstarted`, `QuickAssist`, `BingWeather`) |
| Pasek gry / pasek gier (Game Bar) | Game Bar | Store app name: [Game Bar](https://apps.microsoft.com/detail/9NZKPSTSNW4P); package `Microsoft.XboxGamingOverlay`. Older builds showed "Xbox Game Bar". Store title of `Microsoft.XboxGamingOverlay` is "Game Bar" (checked 2026-10-29). |
| Microsoft 365 Copilot (Office Hub) | Microsoft 365 Copilot app (Office Hub) | Package `Microsoft.MicrosoftOfficeHub`; Store listing: [Microsoft 365 Copilot](https://apps.microsoft.com/detail/9WZDNCRD29V9). The Polish source uses the Store name "Microsoft 365 Copilot". |
| Nowy Outlook dla Windows | the new Outlook for Windows | |
| Host środowiska sklepu Store (zakupy w Microsoft Store) | Store Experience Host (Microsoft Store purchases) | Package `Microsoft.StorePurchaseApp`; Store title "Store Experience Host" ([9NBLGGH4LS1F](https://apps.microsoft.com/detail/9NBLGGH4LS1F)); the Polish source uses the pl-PL Store name "Host środowiska sklepu Store" and keeps the description in parentheses. |
| Ulepszenia zgodności aplikacji | Windows Application Compatibility Enhancements | [Microsoft Store listing](https://apps.microsoft.com/detail/9PCSD6N03BKV) |
| Podłączanie pulpitu zdalnego | Remote Desktop Connection | The Win32 entry name in English Windows (matched by the list as well) |
| Rozszerzenie obrazów HEIF / WebP / RAW | HEIF Image Extension / WebP Image Extension / Raw Image Extension | Store names: [HEIF](https://apps.microsoft.com/detail/9PMMSR1CGPWG), [WebP](https://apps.microsoft.com/detail/9PG2DK419DRG), [Raw](https://apps.microsoft.com/detail/9NCTDW2W1BH8) |
| Rozszerzenie wideo HEVC / AV1 / MPEG-2 / VP9 | HEVC Video Extensions / AV1 Video Extension / MPEG-2 Video Extension / VP9 Video Extensions | Store names: [HEVC](https://apps.microsoft.com/detail/9NMZLZ57R3T7), [AV1](https://apps.microsoft.com/detail/9MVZQVXJBQ9V), [MPEG-2](https://apps.microsoft.com/detail/9N95Q1ZZPMH4), [VP9](https://apps.microsoft.com/detail/9N4D0MSMP0PT) – singular/plural as Microsoft writes them |
| Rozszerzenie wideo kodera AVC | AVC Encoder Video Extension | Package `Microsoft.AVCEncoderVideoExtension`; Store page: [AVC Encoder Video Extension](https://apps.microsoft.com/detail/9PB0TRCNRHFX). |
| Rozszerzenia multimediów sieci Web | Web Media Extensions | [Store listing](https://apps.microsoft.com/detail/9N5TDP8VCMHS) |
| Biblioteki Visual C++ | Visual C++ libraries | Microsoft Visual C++ Redistributable |
| Środowisko .NET 8 | .NET 8 runtime | |
| podstawowe narzędzie systemu / składnik systemu | a basic system tool / part of the system | Reasons of protected apps; "składnik usługi Windows Update" = "a component of the Windows Update service" |
| oprogramowanie firmowe / administrator firmy | company software / the company's administrator | Corporate McAfee and Trellix entries |
| aplikacja producenta / asystent producenta | the manufacturer's app / the manufacturer's assistant | Manufacturer tools (Lenovo, ASUS, Acer, HP, Dell) |
| wersja próbna antywirusa … preinstalowana przez producenta komputera | trial version of the … antivirus, preinstalled by the computer manufacturer | |
| Własny deinstalator potrafi zostawić resztki. | Its own uninstaller can leave leftovers behind. | |
| Instaluje się tylko dla bieżącego konta Windows. | Installs only for the signed-in Windows account. | Last sentence of the install list description (`catalog-apps.json`); Style rule 11 |
| pakiet aplikacji / menu kontekstowe | app package / context menu | Install list warnings ("Also adds the … app package") |
| Autostart (wszystkich kont) | Startup (for all accounts) | RustDesk warning: the Startup folder |

### Catalog – known startup items

Texts of `autostart-known.json` (the `summary` of each entry, table `catalog-autostart-known.json`). Program and product names
(Steam, Battle.net, Realtek Audio Console, ATK Hotkey, G HUB) are not translated.

| Polski | English | Notes/source |
|---|---|---|
| uruchamiany po zalogowaniu / uruchamiany razem z Windows | started at sign-in / started with Windows | Style rule 11 ("sign in") |
| po wyłączeniu / wyłączenie autostartu | when disabled / turning off startup | |
| po ręcznym otwarciu | once you open it | |
| zasobnik (ikona w zasobniku) | notification area (an icon in the notification area) | Windows name of the area next to the clock |
| usługa w tle / usługa EA w tle | background service / the EA background service | The program's service keeps running when startup is turned off |
| silnik ochrony działa w usługach | the protection engine runs in services | Antivirus entries |
| klawisze funkcyjne / klawisze Fn | function keys / Fn keys | |
| gesty wielopalcowe | multi-finger gestures | Touchpad entries |
| status online | online status | |

### Catalog – repairs

Titles of the "Repairs" items (other texts quote them exactly) and the terms of their descriptions and script messages.

| Polski | English | Notes/source |
|---|---|---|
| Wyczyść pamięć DNS / Zresetuj ustawienia sieci | Clear the DNS cache / Reset network settings | Item titles |
| Zresetuj Windows Update / Zresetuj Windows Update i usuń blokady | Reset Windows Update / Reset Windows Update and remove blocks | Item titles; the second is quoted in the Windows Update reset result and in the description of the first |
| Utwórz punkt przywracania teraz / Ochrona systemu | Create a restore point now / System Protection | Item titles; both are quoted in warnings of the other item |
| Sprawdź i napraw pliki systemowe / Wyczyść dysk / Usuń poprzednią instalację Windows | Check and repair system files / Clean up the disk / Remove the previous Windows installation | Item titles; "Clean up the disk" is the program's own item, not the Windows tool Disk Cleanup |
| Napraw winget (Instalator aplikacji) / Napraw Microsoft Store na tym koncie | Repair winget (App Installer) / Repair Microsoft Store on this account | Item titles; "Repair winget" as in "Go to: Repair winget" |
| Bez cofania (w opisach pozycji) | No undo | Only in `docs/en/tweaks`; the program says "Can't be undone" (Concepts) |
| skutku nie potwierdzono | the effect wasn't confirmed | Script messages after a failed verification; see "odczyt zwrotny" = verification ("(odczyt zwrotny)" = "(verified)") |
| Sukces dopiero po … | It counts as success only after … | Descriptions |
| pamięć DNS | DNS cache | [Clear-DnsClientCache](https://learn.microsoft.com/en-us/powershell/module/dnsclient/clear-dnsclientcache) ("Clears the contents of the DNS client cache") |
| brama / maska / karta (sieciowa) | gateway / mask / adapter | IP configuration lines of the network reset ("gateway: none", "(mask 255.255.255.0)"); "brak" = "none" as elsewhere |
| tak / nie (wartość DHCP) | yes / no | Lower case values in the network reset log lines; not the same key as "Nie" = "No" |
| zasady grupy | Group Policy | Style rule 1 |
| typ uruchamiania | startup type | Same as "typ startu" (Concepts) |
| Kosz / folder Pobrane | Recycle Bin / Downloads folder | [Free up drive space in Windows](https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/free-up-drive-space-in-windows) |
| okno „Ochrona systemu” (Konfiguruj → Usuń) | "System Protection" window (Configure → Delete) | "Configure..." on the System Protection tab: [System Protection](https://support.microsoft.com/en-us/windows/experience/backup-recovery/system-protection); "Delete": unverified – only Microsoft Q&A ([2687012](https://learn.microsoft.com/en-us/answers/questions/2687012/unable-to-delete-system-restore-points-using-disk)). |
| „Zatrzymaj” (w uwagach długich napraw) | "Stop" | Short form of the "Stop after this step" button, as the Polish warning shortens it |
| program „optymalizujący” | "optimizing" program | |
| komunikat, że ustawieniami zarządza organizacja | Windows says that your organization manages the settings | Windows shows "Some of these settings are managed by your organization" ([Delivery Optimization](https://support.microsoft.com/en-us/windows/deployment/updates-lifecycle/delivery-optimization-in-windows)); the program paraphrases it. |
| Sklep (Microsoft Store) | the Store | Short form after "Microsoft Store" was named in the same text |
| nośnik instalacyjny / nazwa odwrotna (DNS) | installation media / reverse name | Program texts (`catalog-repair.json`, `repair.json`): "their reverse names (*.in-addr.arpa…)" |
| katalog Winsock / stos IP | Winsock catalog / IP stack | Network reset; `netsh winsock show catalog` |
| naruszenia integralności | integrity violations | SFC result ("did not find any integrity violations") |
| kopia w tle / magazyn kopii w tle | shadow copy / shadow storage | VSS terms (`vssadmin list shadows`, `list shadowstorage`) |
| aktualizacja funkcji | feature update | Windows servicing term |
| uchwyt / dowiązanie symboliczne / junction | handle / symbolic link / junction | Win32 terms; see also "punkt ponownej analizy" (Concepts) |
| karencja (`/StartComponentCleanup`) | grace period | The 30-day period of the component store cleanup task |
| składnik (Windows) / Sprawdzanie składnika / Pobieranie i włączanie | component / Checking the component / Downloading and turning on | .NET Framework 3.5 action; step names in its progress window |

### Catalog – disk, network, security, tools

| Polski | English | Notes/source |
|---|---|---|
| Wyłącz … (pozycja) | Turn off … | Item titles and messages use "turn on / turn off" for Windows features, as Microsoft does ("Turn off hibernation", "Turn off IPv6") |
| hibernacja / uśpienie / hybrydowy stan uśpienia | hibernation / sleep / hybrid sleep | [Distinguishing fast startup from wake-from-hibernation](https://learn.microsoft.com/en-us/windows-hardware/drivers/kernel/distinguishing-fast-startup-from-wake-from-hibernation) |
| Szybkie uruchamianie | fast startup | Lower case mid-sentence, as on Microsoft Learn (same source); Control Panel shows "Turn on fast startup (recommended)" |
| rezerwa miejsca (na aktualizacje) | reserved storage | [How reserved storage works in Windows](https://support.microsoft.com/en-gb/windows/how-reserved-storage-works-in-windows-5bc98443-0711-8038-4621-6a18ddc904f2) |
| czas ostatniego dostępu | last access time | [fsutil behavior](https://learn.microsoft.com/windows-server/administration/windows-commands/fsutil-behavior) (`disablelastaccess`) |
| krótkie nazwy plików 8.3 | 8.3 short file names | Same source (`disable8dot3`); "DOS-style short name" in plain sentences |
| wolumin / dysk / partycja | volume / drive / partition | "the C: drive", "the C: volume" (technical details only; elsewhere "the C: drive", see "dysk C:") |
| udział sieciowy / dysk sieciowy / NAS | network share / network drive / NAS | "old NAS devices" for the plural |
| logowanie gościa / podpisywanie SMB | guest logon / SMB signing | [Enable insecure guest logons in SMB2 and SMB3](https://learn.microsoft.com/en-us/windows-server/storage/file-server/enable-insecure-guest-logons-smb2-and-smb3) |
| po stronie klienta | on the client | "Don't require SMB signing on the client" |
| profil publiczny / profil prywatny (sieci) | public network profile / private profile | Settings › Network & internet › Wi-Fi › Network profile type; [Make a Wi-Fi network public or private in Windows](https://support.microsoft.com/en-us/kb/4043043). Category names in technical details stay `Public` / `Private` / `DomainAuthenticated` |
| wykrywalny w sieci | discoverable on the network | Same source |
| zapora Windows | Windows Defender Firewall | Single name for the firewall: see "Zapora Windows Defender" in Windows names |
| automatyczne szyfrowanie (urządzenia, dysku) | automatic (device, drive) encryption | [Device Encryption in Windows](https://support.microsoft.com/en-us/windows/security/encryption/device-encryption-in-windows); the technical name "BitLocker automatic device encryption" stays as it is |
| odszyfrowywanie / odszyfrowuje | decryption / decrypts | BitLocker; "Decryption of C: in progress" |
| klucze automatycznego odblokowania | auto-unlock keys | BitLocker "Turn on auto-unlock"; [Clear-BitLockerAutoUnlock](https://learn.microsoft.com/en-us/powershell/module/bitlocker/clear-bitlockerautounlock) |
| protektory klucza | key protectors | BitLocker term, same source family |
| menu kontekstowe / menu prawego przycisku | context menu / right-click menu | |
| Pokaż więcej opcji | Show more options | Classic Windows 11 context menu entry |
| Przejmij na własność | Take ownership | Name of the context menu entry added by `sec.take-ownership-menu` (registry value `MUIVerb`), written in the program language at the time the item is applied; the submenu is "Take ownership (administrator)". Detection accepts both the Polish and the English name |
| Administratorzy (grupa) | Administrators | Built-in group, SID S-1-5-32-544 |
| UAC (zgoda w UAC) | UAC prompt ("after you approve the UAC prompt") | The documents use the noun "UAC approval" ("requires UAC approval"), which matches the program text "After you approve the UAC prompt" (`catalog-sec.json`) |
| powłoka (Eksploratora) / pulpit | shell / desktop | "the File Explorer shell (explorer.exe)" |
| Menedżer zadań > Uruchom nowe zadanie | Task Manager > Run new task | "Run new task" as in Task Manager (the redesigned Windows 11 Task Manager shows it in the command bar, not in a File menu) |
| wylogowanie | signing out | Style rule 11 |
| wydanie testowe / szkic (GitHub) | pre-release / draft release | WinUtil description ("without pre-releases and draft releases") |
| tryb zarządzany przez system / przez użytkownika | system-managed / user-managed (mode) | `NtfsDisableLastAccessUpdate` modes, as in the program text (`catalog-disk.json`) |

## Documentation

English versions of the item documents and lists live in `docs/en/` (`docs/en/tweaks/<id>.md`, `docs/en/apps/`,
`docs/en/prep/`); the Polish files in `docs/tweaks/`, `docs/apps/` and `docs/prep/` stay the source. The section headings
come from the template `docs/en/tweaks/README.md`, in the same order as in Polish.

- **Placeholders in angle brackets** are written in backticks (`<date>`), because GitHub hides a bare `<date>` as an HTML
  tag. Inside the English text they are translated: `<data>` → `<date>`, `<czas>` → `<time>`, `<profil>` → `<profile>`,
  `<znacznik>` (time suffix in a copy name, `.dso-<znacznik>`, `wu-policies-<znacznik>.reg`) → `<timestamp>`, `<klucz>` → `<key>`, `<Klasa>` → `<Class>`, `<kultura>` → `<culture>`,
  `<rrrrMMdd-HHmmss>` → `<yyyyMMdd-HHmmss>`, `<SID zalogowanego>` → `<SID of the signed-in user>`.
- **Polish texts read on the test machines** (Windows labels and messages, program output recorded on Polish Windows)
  stay verbatim in Polish with the English text in brackets – `"Odmowa dostępu" (Access is denied)` – only in the
  measurement passages ("VM test", "Defaults on a fresh 26H2", "Observed effect") and in quoted error messages.
  Everywhere else the English Windows name is used without the Polish text.
- **Section names of the Polish-only records** in `docs/zrodla/` are quoted in Polish with a gloss, so the reader can
  find them: `"Wyniki VM" (VM results)`, `"Sonda uzupełniająca" (follow-up probe)`.

| Polski | English | Notes/source |
|---|---|---|
| Werdykt 26H2 | Verdict for 26H2 | Template heading |
| Co zmienia | What it changes | Template heading |
| Źródła | Sources | Template heading |
| Wartości domyślne na świeżym 26H2 | Defaults on a fresh 26H2 | Template heading |
| Detekcja i undo | Detection and undo | Template heading |
| Ryzyka i ostrzeżenia | Risks and warnings | Template heading |
| Test VM | VM test | Template heading |
| Obserwacja skutku | Observed effect | Template heading; optional, as in Polish (older documents don't have it) |
| do uzupełnienia | to be added | Placeholder value |
| brak (wartość rejestru) / brak klucza | none / key missing | Values in "Defaults on a fresh 26H2" |
| Nie sprawdzono: | Not checked: | Start of a line listing what wasn't checked |
| Sprawdzono: | Checked: | Start of a line listing what was checked |
| Odczyt VM 26H2 Home i Pro | Reading from 26H2 Home and Pro VMs | Source type in "Sources" |
| `dostęp <data>` | `accessed <date>` | Access date of a source; the date stays ISO ("accessed 2026-10-18") |
| odwołanie do `docs/zrodla/…` | `docs/zrodla/…` (in Polish) | Added after every reference to a file in `docs/zrodla/`; those records exist only in Polish |
| Etap N / część E / partia X | Stage N / part E / round X | Project stages in the documents: "Stage 4a", "round 1", "Task 9 of the round", "Round C4 research". "Batch" is only the program's series (Key decisions). |
| klasa B (research) | class B | Evidence class of a research source |
| Portować / `Portować jako <x>` / Portować z ograniczeniem | Port / `Port as <x>` / Port with a restriction | Verdict; as in the template ("port / don't port / placebo") |
| nie wchodzi / Nieportowane | Not ported | Verdict; capitalized at the start of the verdict ("Not ported:") |
| Pozycji nie ma w katalogu, nic nie zmienia. Rozważany wpis: | The item isn't in the catalog and changes nothing. Entry considered: | Verdict of an item that didn't make it into the catalog |
| Nie dotyczy: / Nie dotyczy (pozycja nie jest w katalogu). | Not applicable: / Not applicable (the item isn't in the catalog). | Start of "Detection and undo" for actions and for items outside the catalog |
| Odrzucone warianty / Działająca alternatywa (opisana, bez własnej pozycji katalogu) | Rejected variants / Working alternative (described, without its own catalog item) | Recurring headings and lines |
| remis rozstrzygnięty na korzyść nazwy kanonicznej MS | the tie was resolved in favor of the MS canonical name | System panels documents |
| Hint co do listy i polecenia, nie dowód skutku | A hint for the list and the command, not evidence of the effect | WinUtil source line |
| Bez ostrzeżeń w katalogu. | No warnings in the catalog. | "Risks and warnings" |
| Ostrzeżenie w katalogu: / Ostrzeżenia w katalogu: | Warning in the catalog: / Warnings in the catalog: | "Risks and warnings"; not "Catalog warning(s)" |
| Uwaga w katalogu: / Uwagi w katalogu: | Note in the catalog: / Notes in the catalog: | "Risks and warnings"; the `notes` field |
| Poza uwagami w programie (w szczegółach technicznych albo tylko tutaj) | Beyond the notes in the program (in the technical details or only here) | Recurring sentence in "Risks and warnings" |
| skutek uboczny / odmowa (przed zmianą) | side effect / refusal | |
| Przebieg łącznie: | Whole run: | Intro of the run summary in "VM test" |
| `Przebieg VM z <data>` / `Przebieg na VM <data>` | `VM run of <date>` / `VM run on <date>` | Two Polish forms, two English forms |
| przebieg (VM, testu) / przebieg CLI / przebieg `main` | run / CLI run / `main` run | "first run" |
| zaliczone / 0 błędów / pominięte / `Pester zaliczył N` | passed / 0 failed / skipped / `Pester passed N` | Run counts: "722 passed / 0 failed / 25 skipped", "Pester passed 140, 0 failed, 10 skipped"; not "0 failures" |
| przypadek / sonda / sonda uzupełniająca / główna sonda | case / probe / follow-up probe / main probe | "Case `net-smb-harden`", "probe 7" |
| eksploracja | exploration | "C4 exploration", "The exploration of 2026-10-21 passed" |
| prawdziwy restart / ulotny znacznik | real restart / volatile marker | Restart proof in "VM test" (later `LastBootUpTime`, the marker disappears) |
| bezpieczniki (w testach harnessu) | tripwires | Commands that throw in a test when they are called without a mock |
| smoke / mock / fake | smoke test / mock / fake | Test doubles: "engine tests on fakes" |
| strażnik / plik-strażnik / wartownik | guard / guard file / sentinel | `ServicingGuard`, the shell guard; "wartownik" = a sentinel value (`KeyPresentAfterUndo`) |
| funkcja pomocnicza | helper function | |
| stan po apply potwierdzony niezależnym odczytem | state after apply confirmed by an independent reading | |
| stan końcowy = stan przed | final state = state before | "VM test"; capitalized at the start of a sentence ("Final state = state before"); not "end state" |
| undo z wartości domyślnych | undo to defaults | Same family as "Undone to defaults" |
| stan efektywny / rozjazd / odczyt stanu fabrycznego | effective state / mismatch / factory-state reading | |
| proces żyje / odpytuje w pętli | the process is running / polls in a loop | `Check` wording of panel items |
| zapis przez API rejestru | write through the registry API | "written through the registry API in C#" |
| HKCU procesu Administratora | the `HKCU` of the Administrator process | Per-user items tested as Administrator |
| podniesiona sesja / zadanie interaktywne podniesione | elevated session / elevated interactive task | |
| zadanie Harmonogramu | Task Scheduler task | |
| Nietestowane na VM | Not tested on the VM | Next to "Checked:" / "Not checked:" |
| niezmierzone / do potwierdzenia na sprzęcie | not measured / to be confirmed on hardware | Caveats; bold kept where Polish has it |
| pomiar / za pomiarem | measurement / as cited in the measurement | "za pomiarem" = the address comes from the measurement record |
| oględziny | visual check | |
| `Raporty lokalne: <ścieżka> (katalog w .gitignore)` | `Local reports: <path> (folder in .gitignore)` | "katalog" = folder (Concepts) |
| raporty poza gitem / surowe wyniki poza gitem | reports outside git / raw results outside git | |
| Raporty lokalne poza gitem. | Reports are local, outside git. | "VM test"; not "Local reports outside git" (different from `Local reports: <path>` above) |
| Odczyt z VM DSO-26H2-Home i DSO-26H2-Pro / Odczyt hosta deweloperskiego | Reading from the DSO-26H2-Home and DSO-26H2-Pro VMs / Reading from the development host | Source types in "Sources" |
| MS-archiwum / archiwalny blog / hint | MS archive / archived blog / hint | Source types; "hint" = a non-Microsoft source |
| pobrana dwukrotnie | fetched twice | "Sources" |
| j.w. / jw. | as above | |
| Niepotwierdzone / Odrzucone (z powodem) | Unconfirmed / Rejected (with reason) | Sections: "Niepotwierdzone" in `docs/prep`, "Odrzucone (z powodem)" in `docs/apps/install-README.md` |
| Cel / Źródło / Sprawdzono / Producent | Purpose / Source / Checked / Manufacturer | `docs/prep` column headers |
| chipset / grafika / wsparcie / wsparcie-numer | chipset / graphics / support / support-number | `docs/prep` purpose values |
| Lista – pozycje z dowodem (N) | List – entries with evidence (N) | `docs/apps/install-README.md` heading |
| zamiast tego `install.rustdesk` z GitHuba | use `install.rustdesk` from GitHub instead | `docs/apps/install-README.md` rejection reason |
| Decyzje na granicy / Źródła rozpoznania | Borderline decisions / Identification sources | `docs/apps` headings |
| wchodzi (werdykt w tabeli listy) / zakres: komputer / konto | in / scope: computer / account | `docs/apps` tables |
| zależności uruchomieniowe / ponowienie / faza `network` | runtime dependencies / retry / `network` phase | `docs/apps`; as "Środowiska uruchomieniowe" = Runtimes |
| kłódka | padlock | |
| bez błędów (podsumowanie przebiegu) | without errors | "both without errors"; the counts stay "N passed / 0 failed / N skipped" (row "zaliczone / 0 błędów / pominięte") |
| z tym zastrzeżeniem / z zastrzeżeniem (wchodzi do `main`) | with this caveat / with a caveat | Not "reservation" |
| Nie można uruchomić określonej usługi, ponieważ jest ona wyłączona… | The service cannot be started, either because it is disabled or because it has no enabled devices associated with it. | ERROR_SERVICE_DISABLED (1058), [System Error Codes (1000-1299)](https://learn.microsoft.com/en-us/windows/win32/debug/system-error-codes--1000-1299-) |
| liczby w prozie `docs/en` | `4,988`, `1,200 s` | Comma thousands separator from 1,000; program texts, code spans and quoted measured output stay without it; decimals use a point |
| wersja przenośna | portable version | README, strona, instalator |
| instalator (DSOptimizera) | installer | pliki wydania |

## Windows names

| Polski | English | Notes/source |
|---|---|---|
| Ustawienia (aplikacja Windows) | Settings | [System configuration tools in Windows](https://support.microsoft.com/en-us/windows/experience/system-configuration-tools-in-windows) |
| Windows Update | Windows Update | [Install Windows Updates](https://support.microsoft.com/en-us/windows/deployment/updates-lifecycle/install-windows-updates) |
| Opcje zaawansowane | Advanced options | Settings › Windows Update › Advanced options; [Automatically get recommended and updated hardware drivers](https://support.microsoft.com/en-gb/windows/hardware/drivers/automatically-get-recommended-and-updated-hardware-drivers) |
| Aktualizacje opcjonalne | Optional updates | Same source; "Under Additional options, select Optional updates" |
| Opcjonalne aktualizacje sterowników | Optional driver updates | Program's own label; same source |
| Menedżer urządzeń | Device Manager | [Update drivers through Device Manager in Windows](https://support.microsoft.com/en-us/windows/update-drivers-through-device-manager-in-windows-ec62f46c-ff14-c91d-eead-d7126dc1f7b6) |
| Ochrona systemu | System Protection | Capitalized as a feature name, also mid-sentence; [System Protection](https://support.microsoft.com/en-us/windows/experience/backup-recovery/system-protection) |
| Przywracanie systemu | System Restore | Same source |
| punkt przywracania | restore point | Lower case mid-sentence; same source |
| Microsoft Store | Microsoft Store | [Fix problems with apps from Microsoft Store](https://support.microsoft.com/en-us/accounts-billing/fix-problems-with-apps-from-microsoft-store) |
| Instalator aplikacji | App Installer | Package that delivers winget; [Use WinGet to install and manage applications](https://learn.microsoft.com/en-us/windows/package-manager/winget/) |
| winget | winget | Same source. Microsoft now writes "WinGet"; the program keeps "winget" as the command name, same as in Polish; lower case also at the start of a sentence ("winget doesn't work…"); [Use WinGet](https://learn.microsoft.com/en-us/windows/package-manager/winget/) ("run WinGet by typing 'winget'"). |
| Zabezpieczenia Windows | Windows Security | [Stay protected with the Windows Security app](https://support.microsoft.com/en-us/windows/security/windows-security/stay-protected-with-the-windows-security-app) |
| Microsoft Defender | Microsoft Defender | Same source |
| Zapora Windows Defender | Windows Defender Firewall | [Firewall and network protection in the Windows Security app](https://support.microsoft.com/en-us/windows/security/windows-security/firewall-and-network-protection-in-the-windows-security-app). Name of the classic Control Panel applet ([Windows Firewall tools](https://learn.microsoft.com/en-us/windows/security/operating-system-security/network-security/windows-firewall/tools), updated 2026-10-08). The product is "Windows Firewall" in documentation and "Microsoft Defender Firewall" in Windows Security; the applet keeps its name. |
| Harmonogram zadań | Task Scheduler | [Task Scheduler](https://learn.microsoft.com/en-us/windows/win32/taskschd/task-scheduler-start-page) |
| Panel sterowania | Control Panel | [System configuration tools in Windows](https://support.microsoft.com/en-us/windows/experience/system-configuration-tools-in-windows) |
| Zarządzanie komputerem | Computer Management | Same source |
| Podgląd zdarzeń | Event Viewer | Same source |
| Menedżer zadań | Task Manager | Same source |
| Usługi | Services | [Fix problems in Windows Search](https://learn.microsoft.com/en-us/troubleshoot/windows-client/shell-experience/fix-problems-in-windows-search) ("open Services") |
| Oczyszczanie dysku | Disk Cleanup | [Free up drive space in Windows](https://support.microsoft.com/en-us/windows/experience/storage-filemanagement/free-up-drive-space-in-windows) |
| Optymalizacja dostarczania | Delivery Optimization | Disk cleanup step and Windows feature; [Delivery Optimization for Windows updates](https://learn.microsoft.com/en-us/windows/deployment/do/waas-delivery-optimization) |
| Poprzednie instalacje systemu Windows | Previous Windows installation(s) | Disk Cleanup option; the program also matches the handler name "Previous Installations" in Windows – that text is not translated. Source: [KB5012334](https://support.microsoft.com/en-us/topic/kb5012334-delete-the-windows-old-folder-using-storage-sense-in-the-settings-app-e12f9d84-ad7f-4780-9406-465670157f8e) ("Select the Previous Windows installation(s) checkbox."). |
| BitLocker | BitLocker | [BitLocker overview](https://support.microsoft.com/en-us/windows/security/encryption/bitlocker-overview) |
| klucz odzyskiwania | recovery key | [Find your BitLocker recovery key](https://support.microsoft.com/en-us/windows/security/encryption/find-your-bitlocker-recovery-key) |
| Szyfrowanie urządzenia | Device encryption | [Device Encryption in Windows](https://support.microsoft.com/en-us/windows/security/encryption/device-encryption-in-windows) |
| Eksplorator | File Explorer | [File Explorer in Windows](https://support.microsoft.com/en-us/windows/experience/fileexplorer/file-explorer-in-windows) |
| Kontynuuj (Eksplorator plików, folder bez dostępu) | Continue | Button in File Explorer's prompt for a folder the account can't open; it permanently adds the account to the folder's permissions. Labels checked on Windows 11 26H2 virtual machines: „Kontynuuj | Anuluj” (Polish), "Continue | Cancel" (English). Since 4.0.8 the program folder gives Users read access, so this prompt no longer appears for it |
| pasek zadań | taskbar | Lower case. [Microsoft Style Guide – taskbar](https://learn.microsoft.com/en-us/style-guide/a-z-word-list-term-collections/t/taskbar) ("One word."). |
| Programy i funkcje | Programs and Features | [Uninstall or remove apps and programs in Windows](https://support.microsoft.com/en-us/windows/uninstall-or-remove-apps-and-programs-in-windows-4b55f974-2cc6-2d2b-d092-5905080eaf98) |
| Zainstalowane aplikacje | Installed apps | Settings › Apps › Installed apps; same source |
| Instalator Windows | Windows Installer | MSI service; [Windows Installer](https://learn.microsoft.com/en-us/windows/win32/msi/windows-installer-portal) |
| Podstawowa karta graficzna Microsoft | Microsoft Basic Display Adapter | [Microsoft basic display adapter in Windows](https://support.microsoft.com/en-us/windows/hardware/display-graphics/microsoft-basic-display-adapter-in-windows) |
| Aktywacja Windows | Windows activation | Settings › System › Activation; [Activate Windows](https://support.microsoft.com/en-us/windows/activation/activate-windows) |
| klucz produktu | product key | Same source |
| Administrator Protection | Administrator protection | Sentence case as on Microsoft Learn (Polish text keeps its own form); [Administrator protection](https://learn.microsoft.com/en-us/windows/security/application-security/application-control/administrator-protection/) |
| Opcje zasilania | Power Options | Control Panel name; see "Catalog – system panels" |
| Właściwości systemu | System Properties | See "Catalog – system panels" |
| Połączenia sieciowe | Network Connections | See "Catalog – system panels" |
| Urządzenia i drukarki | Devices and Printers | See "Catalog – system panels" |
| Zabezpieczenia i konserwacja | Security and Maintenance | See "Catalog – system panels" |
| Home / Pro / Enterprise / Education | Home / Pro / Enterprise / Education | Windows editions, not translated; "Enterprise i Education" → "Enterprise and Education" |
| Uzyskaj pomoc | Get Help | Inbox app (`Microsoft.GetHelp`); [Get Help for Microsoft personal account users](https://support.microsoft.com/en-us/support/get-help/get-help-for-microsoft-personal-account-users) ("you can use the Get Help app") |
| Łącze z telefonem | Phone Link | Inbox app; [Setting up photos in the Phone Link](https://support.microsoft.com/en-us/windows/apps/phonelink/setting-up-photos-in-the-phone-link) |
| Urządzenia przenośne | Mobile devices | Settings › Bluetooth & devices › Mobile devices; [Manage Mobile devices in Windows](https://support.microsoft.com/en-us/windows/apps/phonelink/manage-mobile-devices-in-windows) |
| Eksplorator Windows (proces w Menedżerze zadań) | Windows Explorer | The `explorer.exe` entry in Task Manager – not the app name File Explorer; [Troubleshooting blank screens in Windows](https://support.microsoft.com/en-us/windows/hardware/display-graphics/troubleshooting-blank-screens-in-windows) ("Find Windows Explorer, right-click it, and select Restart.") |
| Włącz ochronę systemu | Turn on system protection | Option in the System Protection › Configure dialog; [System Protection](https://support.microsoft.com/en-us/windows/experience/backup-recovery/system-protection) ("Select Turn on system protection.") |
| Historia aktualizacji / Sprawdź aktualizacje | Update history / Check for updates | Settings › Windows Update; [Windows Update: FAQ](https://support.microsoft.com/en-us/windows/windows-update-faq-8a903416-6f45-0718-f5c7-375e92dddeb2) |
| Aktualizacje definicji | Definition updates | Group in Update history. unverified – no Microsoft page with the Update history headings; term defined in [Standard terminology for software updates](https://learn.microsoft.com/en-us/troubleshoot/windows-client/installing-updates-features-roles/standard-terminology-software-updates); heading only in third-party guides. |
| karta „Zaawansowane” (Właściwości systemu) | "Advanced" tab | `SystemPropertiesAdvanced.exe` ("Advanced system properties", [Executing Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/executing-control-panel-items)); tab label: [Memory allocation errors can be caused by slow page file growth](https://learn.microsoft.com/en-us/troubleshoot/windows-client/performance/slow-page-file-growth-memory-allocation-errors) ("on the **Advanced** tab", Windows 11). |
| Usługi kryptograficzne | Cryptographic Services | Service display name (`CryptSvc`); [Security guidelines for system services](https://learn.microsoft.com/en-us/windows-server/security/windows-services/security-guidelines-for-disabling-system-services-in-windows-server) |
| Centrum sieci i udostępniania / Centrum akcji | Network and Sharing Center / Action Center | [Canonical Names of Control Panel Items](https://learn.microsoft.com/en-us/windows/win32/shell/controlpanel-canonical-names) (`Microsoft.NetworkAndSharingCenter`; `Microsoft.ActionCenter` is Windows 7–8.1) |
| Funkcje systemu Windows (okno) | Windows Features | Window for turning optional Windows components on and off; [Install .NET Framework 3.5](https://learn.microsoft.com/en-us/dotnet/framework/install/dotnet-35-windows) ("Search for **Windows Features** and open it.") |
| Odmowa dostępu. / Nie można odnaleźć określonego pliku. | Access is denied. / The system cannot find the file specified. | Windows error messages (`ERROR_ACCESS_DENIED`, `ERROR_FILE_NOT_FOUND`); [System Error Codes (0-499)](https://learn.microsoft.com/en-us/windows/win32/debug/system-error-codes--0-499-) |
| nie można odnaleźć pliku (Uruchamianie, Win+R) | cannot find the file | Short gloss in `panels.visual-effects`. unverified – the Run dialog text "Windows cannot find '…'. Make sure you typed the name correctly, and then try again." only in Microsoft Q&A ([1471857](https://learn.microsoft.com/en-us/answers/questions/1471857)). |
| Wykonanie serwera nie powiodło się | Server execution failed | COM error 0x80080005 (`CO_E_SERVER_EXEC_FAILURE`); [Error code 80080005 when you start many COM+ applications](https://learn.microsoft.com/en-us/troubleshoot/windows-server/application-management/error-8008005-when-start-complus-applications) ("server execution failed") |
