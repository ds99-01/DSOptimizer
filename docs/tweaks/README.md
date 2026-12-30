# Dokumentacja pozycji katalogu

Każda pozycja katalogu ma plik `docs/tweaks/<id>.md`, gdzie `<id>` to dokładnie `id` z JSON-a w `src/DSOptimizer.Catalog/catalog/`
(test `Definitions_HaveDocsFile` pilnuje, żeby żadna pozycja nie została bez dokumentu). Układ pliku jest stały: osiem sekcji
poniżej, w tej kolejności. Ten plik jest szablonem: skopiuj nagłówki do nowego `<id>.md` i zastąp jednolinijkowe instrukcje treścią.

## Werdykt 26H2
Jedno zdanie: czy pozycja ma sens na Windows 11 26H2 (jest w programie / nie ma w programie / placebo) i dlaczego. Pozycję, która jest w programie, zacznij od zdania w rodzaju „Jest w programie jako ustawienie, ryzyko: bezpieczne.” (rodzaj: ustawienie, akcja albo panel systemowy; ryzyko: bezpieczne, ostrożnie albo eksperymentalne).

## Co zmienia
Wypisz dokładnie, co jest dotykane: klucze rejestru (ścieżka, nazwa, typ, wartość), usługi, komendy i skrypty.
Panel albo launcher z polem `launch`: plik i argumenty dosłownie.

## Źródła
URL-e z datą dostępu i rodzajem źródła (MS Learn, dokumentacja producenta, test na VM 26H2, kod WinUtil).

## Wartości domyślne na świeżym 26H2
Wartości odczytane z czystej VM 26H2 Home i Pro, z datą odczytu (brak klucza zapisz wprost jako "brak").

## Detekcja i undo
Jak katalog wykrywa stan (`Applied` / `NotApplied`) i jak działa cofnięcie; co jest snapshotem, a co tylko fallbackiem `original`.

## Ryzyka i ostrzeżenia
Poziom ryzyka, skutki uboczne oraz teksty pokazywane użytkownikowi, zgodne z polami `risk`, `warnings` i `notes` w katalogu:
- **ostrzeżenie** (`warnings`, w programie z trójkątem): tylko realna szkoda, czyli utrata danych, słabsza ochrona, coś przestaje działać, brak albo niepełne cofanie, Microsoft odradza;
- **uwaga** (`notes`, w programie zwykły tekst): czas trwania, zakres, potrzebny internet i inne rzeczy, które mogą zaskoczyć, ale nie szkodzą.
Zacytuj je zdaniem „Ostrzeżenie w katalogu: …” i „Uwaga w katalogu: …”, a gdy ostrzeżeń nie ma, napisz „Bez ostrzeżeń w katalogu.”. O restarcie, Eksploratorze,
ponownym zalogowaniu i napisie o organizacji program mówi sam z pól `requiresReboot`, `effectAfter` i `organizationNotice`, więc teksty tego nie powtarzają.
Ostrzeżenie o skutku cofnięcia ma w katalogu także numer w polu `undoWarnings`: okno cofania pokazuje tylko takie ostrzeżenia.

## Test VM
Wynik testu na VM: data, build, edycja (Home/Pro) i język Windows, `Passed` albo `Skipped` z powodem, bez nazw maszyn i numerów
przebiegów. Każdy brak zapisz raz, zdaniem „Nie sprawdzono: …”. Pełne zapisy testów trzymaj poza opisem pozycji.

## Obserwacja skutku
Dowód realnego skutku: Home i Pro osobno, każda z metodą obserwacji (zrzut, UIA, proces, Ustawienia),
wynikiem i datą. Sam zapis wartości nie jest dowodem. Pozycja bez obserwowanego skutku na danej edycji dostaje `editions`
(`NotSupported` na pozostałych); bez żadnego dowodu wypada z katalogu.
