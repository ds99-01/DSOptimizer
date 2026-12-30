# Przełączniki Eksploratora i paska zadań: pomiar 2026-12-30

Windows 11 26H2, build 26300.10251: Home po polsku i Pro po angielsku, konto lokalne. W pomiarze wartości zapisywał i cofał skrypt w sesji zalogowanego użytkownika. Osobna próba przez program jest w sekcji „Próba przez program”.

## Wartości zastane
| Wartość | Home | Pro | Po otwarciu Eksploratora i Ustawień |
|---|---|---|---|
| `HideFileExt` | DWORD 1 | DWORD 1 | bez zmian |
| `Hidden` | DWORD 2 | DWORD 2 | bez zmian |
| `ShowSuperHidden` | DWORD 0 | DWORD 0 | bez zmian |
| `LaunchTo` | brak | brak | bez zmian |
| `TaskbarAl` | brak | brak | bez zmian |
| `ShowTaskViewButton` | brak | brak | bez zmian |
| `SearchboxTaskbarMode` | DWORD 2 | DWORD 2 | bez zmian |
| `SearchboxTaskbarModeCache` | DWORD 1 | DWORD 1 | bez zmian |

Takie same wartości miało nowe konto ok. 2 minuty po pierwszym zalogowaniu.

## Skutek
Każdy wiersz dotyczy obu systemów.

| Pozycja | Zapis | Po 2 s | Po 10 s | Po restarcie Eksploratora | Po zalogowaniu | Po restarcie komputera i 15 min z siecią | Po cofnięciu | Po usunięciu wartości |
|---|---|---|---|---|---|---|---|---|
| Rozszerzenia nazw | `HideFileExt` = 0 | nowe okno pokazuje rozszerzenie | pulpit i starsze okno bez zmian, zmiana po F5 | bez zmian | bez zmian | bez zmian | `1`: nowe okno od razu, starsze okno i pulpit po F5 | widok domyślny |
| Ukryte pliki | `Hidden` = 1 | nowe okno pokazuje ukryty plik | pulpit i starsze okno po F5 | bez zmian | bez zmian | bez zmian | `2`: plik znika po F5 | widok domyślny |
| „Ten komputer” | `LaunchTo` = 1 | nie sprawdzono | nie sprawdzono | bez zmian | bez zmian | bez zmian | usunięcie: „Widok główny” | widok domyślny |
| Ikony do lewej | `TaskbarAl` = 0 | Start przy lewej krawędzi (z 263 px w Pro i 268 px w Home na 0) | bez zmian | bez zmian | bez zmian | bez zmian | usunięcie: po 2 s Start wraca na środek | widok domyślny |
| „Widok zadań” | `ShowTaskViewButton` = 0 | przycisku nie ma | bez zmian | bez zmian | bez zmian | bez zmian | usunięcie: po 2 s przycisk wraca | widok domyślny |
| Wyszukiwanie | `SearchboxTaskbarMode` = 0 | pola nie ma | bez zmian | bez zmian | bez zmian | bez zmian | `2`: po 2 s pole wraca | widok domyślny |

Po usunięciu wartości widok był domyślny od razu, po restarcie Eksploratora i po ponownym zalogowaniu. Windows nie odtworzył żadnej z sześciu wartości.

## Zmiana przez użytkownika w Windows
Na obu systemach, ten sam typ DWORD:

| Wartość | Co zapisuje Windows |
|---|---|
| `HideFileExt` | menu Eksploratora: rozszerzenia włączone 0, wyłączone 1 |
| `Hidden` | menu Eksploratora: ukryte włączone 1, wyłączone 2; `ShowSuperHidden` bez zmian |
| `LaunchTo` | Opcje Eksploratora plików: „Ten komputer” 1, widok główny 2 (wartość zostaje) |
| `TaskbarAl` | Ustawienia: do lewej 0, środek 1 (wartość zostaje) |
| `ShowTaskViewButton` | Ustawienia: wyłączony 0, włączony 1 |
| `SearchboxTaskbarMode` | Ustawienia: ukryte 0, ikona 1, pole 2, ikona z etykietą 3 |

## Co działa obok
- Win+Tab otwiera widok zadań przy ukrytym przycisku.
- Win+S i pisanie w menu Start wyszukują przy ukrytym polu.
- Ukryty plik systemowy nie pokazał się ani razu, a `ShowSuperHidden` miało przez cały pomiar wartość 0.
- Przy ikonach wyrównanych do lewej przycisk Start nie przesuwa się po otwarciu pięciu programów (przy środku przesuwa się o 40 px). Przycisk widżetów przechodzi z lewej strony paska na prawą.

## Próba przez program
2026-12-30, te same dwa systemy i ten sam build. Zastosowanie i cofnięcie wykonywał DSOptimizer.

- **Automatyczny test:** sześć pozycji zaliczonych na obu. Program zapisał wartość i wykrył `Applied`, cofnięcie przywróciło stan startowy, konto administratora bez zmian.
- **Sprawdzenie na ekranie:** sześć pozycji zaliczonych na obu. Skutek był widoczny po zastosowaniu, po restarcie Eksploratora i po ponownym zalogowaniu, a po cofnięciu widok wracał. Pulpit przy rozszerzeniach i ukrytych plikach pokazał zmianę po restarcie Eksploratora; ukryty plik systemowy nie pokazał się ani razu.
- **Baner o zmienionych ustawieniach:** sprawdzony na jednej pozycji, ikonach wyrównanych do lewej, na Pro. Po zastosowaniu w programie i powrocie do środka w Ustawieniach (Windows zapisał `TaskbarAl` = 1) program po uruchomieniu pokazał baner. „Cofnij” w „Historii zmian” zakończyło się bez błędu, baner zniknął, wartość została usunięta, ikony zostały na środku. Przy kolejnym uruchomieniu banera nie było.

## Nie sprawdzono
- Synchronizacji z kontem Microsoft, paska przy innej krawędzi ekranu, kilku monitorów, Windows 11 24H2 i 25H2.
- Trwałości dłuższej niż 15 minut z siecią.
- Banera po ręcznej zmianie przy pozostałych pięciu pozycjach ani w Windows Home.
