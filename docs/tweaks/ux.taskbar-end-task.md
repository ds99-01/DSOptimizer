# ux.taskbar-end-task – Dodaj „Zakończ zadanie” do menu na pasku zadań

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Test na VM 26H2 (Home i Pro) pokazał realny skutek. Źródło MS dla przełącznika: MS Learn „Advanced Windows Settings” (System > Zaawansowane, pozycja Taskbar – End Task); nazwy wartości rejestru strona nie podaje, ją potwierdza test na VM. Pozycja jest ręczna: `suggested=false`.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\TaskbarDeveloperSettings`, wartość `TaskbarEndTask`, **DWord**, ustawiana na `1`; `scope=user` (hive zalogowanego użytkownika).
- Na świeżym 26H2 nie ma ani wartości, ani klucza `TaskbarDeveloperSettings` (tworzy go dopiero przełącznik w Ustawieniach). Apply tworzy klucz, undo usuwa wartość i pusty klucz utworzony przez apply.
- Apply nie restartuje Eksploratora. Pozycja pojawia się w menu po restarcie Eksploratora: użyj akcji `tools.restart-explorer` albo zaloguj się ponownie.

## Źródła
- https://learn.microsoft.com/en-us/windows/advanced-settings/ – MS Learn „Advanced Windows Settings” (2026-01-22): przełącznik „Enable end task in taskbar by right click” w System > Zaawansowane (25H2 i nowsze; wcześniej Dla deweloperów).
- https://blogs.windows.com/windowsdeveloper/2023/09/26/new-experiences-designed-to-make-every-developer-more-productive-on-windows-11/ – Microsoft, 2023-09-26, dostęp 2026-12-30: program można zamknąć prawym kliknięciem na pasku zadań, bez otwierania Menedżera zadań.
- https://support.microsoft.com/en-us/servicing/os/windows-11/2024/07/july-25-2024-kb5040527-os-builds-22621-3958-and-22631-3958-preview – Microsoft, 2024-07-25, dostęp 2026-12-30: „The End task option no longer shows a not responding dialog before it stops a task.”
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457): mechanizm odczytany z przełącznika w Ustawieniach i zmiana przez API rejestru.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro, 2026-10-21: `TaskbarEndTask` **brak wartości** (wyłączone), klucz `TaskbarDeveloperSettings` **brak** (Home i Pro identycznie). Przełącznik w Ustawieniach przełączony tam i z powrotem zostawia wartość jawną `0` zamiast braku.

## Detekcja i undo
- Detekcja: `TaskbarEndTask` = DWORD 1 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = usunięcie wartości i klucza `TaskbarDeveloperSettings`, jeśli powstał przy apply); `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`.
- Ostrzeżenie w katalogu: „Niezapisane dane w programie zamkniętym przez „Zakończ zadanie” mogą przepaść.” „Zakończ zadanie” kończy proces programu.
- Że pozycja pojawia się dopiero po restarcie Eksploratora, mówi pole `effectAfter` = `explorerRestart`.
- DSOptimizer sam Eksploratora nie restartuje (robi to pozycja `tools.restart-explorer`). Ostrzeżenie o utracie danych opisuje zakończenie procesu, nie pomiar.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied` (potwierdzone niezależnym odczytem), po cofnięciu `NotApplied`. Cofnięcie usunęło też klucz `TaskbarDeveloperSettings` utworzony przez apply. HKCU konta Administratora się nie zmieniło.

## Obserwacja skutku
- **Pro** (angielski Windows) i **Home** (polski Windows), 2026-12-28, build 26300.10251, zmiana i cofnięcie programem 4.0.9: po restarcie Eksploratora pozycja jest w menu przycisku programu, po cofnięciu i kolejnym restarcie znika.
- **Home** i **Pro**, 2026-10-21. Metoda: odczyt pozycji menu przycisku programu na pasku zadań po restarcie Eksploratora. Wynik ten sam na obu: z `TaskbarEndTask`=1 menu ma pozycję „Zakończ zadanie”; po cofnięciu i restarcie Eksploratora pozycji nie ma.
