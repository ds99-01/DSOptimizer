# privacy.widgets – Wyłącz Widżety

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Test na VM 26H2 (Home i Pro) pokazał realny skutek. Opisane przez Microsoft w Policy CSP (Pro i wyższe, bez Home); dla Home dowodem jest test na VM.

## Co zmienia
- `HKLM\SOFTWARE\Policies\Microsoft\Dsh`, wartość `AllowNewsAndInterests`, **DWord**, ustawiana na `0`; `scope=machine`.
- Na świeżym 26H2 nie ma ani wartości, ani klucza `Dsh`. Apply tworzy klucz, undo usuwa wartość i pusty klucz `Dsh` utworzony przez apply.
- Apply nie restartuje Eksploratora. Przycisk Widżetów znika z paska zadań po restarcie Eksploratora: użyj akcji `tools.restart-explorer` albo zaloguj się ponownie. Tablica jest zablokowana od razu.
- Rozważany wariant użytkownika `HKCU\...\Explorer\Advanced\TaskbarDa` nie wchodzi, bo zapis blokuje system (patrz `privacy.widgets-taskbar-da.md`).

## Źródła
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457): mechanizm odczytany z przełącznika w Ustawieniach i zmiany polityki przez API rejestru (.NET `RegistryKey`).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: `HKLM\SOFTWARE\Policies\Microsoft\Dsh` **brak klucza**, `AllowNewsAndInterests` **brak wartości** (Home i Pro identycznie).

## Detekcja i undo
- Detekcja: `AllowNewsAndInterests` = DWORD 0 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = usunięcie wartości i klucza `Dsh`, który powstał przy apply); `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Ostrzeżenie w katalogu: „Przycisk zniknie po ponownym zalogowaniu (albo po restarcie Eksploratora w „Naprawach i narzędziach”).”
- Restart Eksploratora to pozycja `tools.restart-explorer`. Przełącznik „Widżety” w Ustawieniach jest po zmianie wyszarzony (polityka go blokuje i nie da się tego uniknąć).

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt, a po cofnięciu stan był taki jak przed zmianą. Klucz `Dsh` utworzony przy zastosowaniu po cofnięciu nie istnieje.

## Obserwacja skutku
- **Pro** (angielski Windows) i **Home** (polski Windows), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: przycisk znika z paska zadań po restarcie Eksploratora, a po cofnięciu i kolejnym restarcie wraca.
- **Home** i **Pro** (ten sam wynik), polski Windows, 2026-10-21. Metoda: odczyt Ustawień (UI Automation), zrzuty, klawisze Win+W. Wynik po zapisie `AllowNewsAndInterests` = 0: Win+W nie otwiera tablicy, a przełącznik „Widżety” w Ustawieniach jest wyszarzony i wyłączony. Przycisk na pasku znika po restarcie Eksploratora (bez restartu jeszcze go widać, choć tablica jest zablokowana). Po cofnięciu Win+W znowu otwiera tablicę, przełącznik jest aktywny, a przycisk wraca po restarcie Eksploratora.
