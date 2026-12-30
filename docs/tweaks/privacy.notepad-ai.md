# privacy.notepad-ai – Wyłącz funkcje AI w Notatniku

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Nie należy do sugerowanych. Jedna wartość opisana przez Microsoft; test na VM 26H2 (Home i Pro) pokazał, że z Notatnika znika przycisk „Writing tools” / „Narzędzia do pisania” (funkcje AI), a po zmianie Notatnik się uruchamia i działa. `risk=caution`, bo znika funkcja Notatnika.

## Co zmienia
- `HKLM\SOFTWARE\Policies\WindowsNotepad`, wartość **DWord** `DisableAIFeatures` ustawiana na `1`; `scope=machine`.
- Na świeżym 26H2 nie ma klucza `WindowsNotepad` (klucz `HKLM\SOFTWARE\Policies` istnieje). Apply tworzy klucz, undo usuwa wartość i klucz, jeśli powstał przy zmianie i jest pusty.
- Bez restartu Windows. Notatnik w teście był uruchamiany od nowa w każdej fazie; czy otwarte już okno Notatnika pokazuje zmianę od razu, nie sprawdzono.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-11-07 (build 26300.9457, nieaktywowany Windows, konto lokalne, z siecią): zapis przez API rejestru (.NET) i obserwacja okna Notatnika (UI Automation, zrzuty).
- Microsoft Learn, „Manage AI features in Notepad”: https://learn.microsoft.com/en-us/windows/client-management/manage-notepad (ms.date 2025-04-30, dostęp 2026-11-07): „To disable AI features in Notepad, set the `DisableAIFeatures` registry value to `1` under `HKLM:\SOFTWARE\Policies\WindowsNotepad`.”; wymagania: „Windows 11, version 22H2 or later.”, „Notepad version 11.2503.16.0 or later.”. Typu danych strona nie podaje; **DWord** za Win11Debloat i WinUtil.
- Win11Debloat: https://github.com/Raphire/Win11Debloat (gałąź master), plik `Regfiles/Disable_Notepad_AI_Features.reg`, linie 2–3; dostęp 2026-11-06.
- WinUtil: https://github.com/ChrisTitusTech/winutil (gałąź main), plik `config/tweaks.json`, linie 953–975; dostęp 2026-11-06.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (angielski Windows), 2026-11-07: klucz `HKLM\SOFTWARE\Policies` istnieje, klucza `HKLM\SOFTWARE\Policies\WindowsNotepad` i wartości `DisableAIFeatures` **brak** (w Notatniku przycisk „Writing tools”).

## Detekcja i undo
- Detekcja: `DisableAIFeatures` = `1` -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie; wartość, która już była, wraca) i usuwa klucz `WindowsNotepad`, jeśli utworzyło go apply i jest pusty. `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `HKLM\SOFTWARE\Policies` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=false`: z Notatnika znika przycisk „Writing tools” / „Narzędzia do pisania” (narzędzia AI).
- Ostrzeżenie w katalogu: „Funkcje AI Notatnika (przycisk „Narzędzia do pisania”) będą niedostępne, aż cofniesz tę pozycję.”
- Według Microsoftu wartość działa w Notatniku od wersji 11.2503.16.0; w teście był Notatnik 11.2605.34.0.

## Test VM
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** na Home (angielski Windows) i Pro (angielski i polski Windows). Test wykrył stan przed zmianą (`NotApplied`), zastosował pozycję (`Applied`), cofnął ją i znowu wykrył `NotApplied`. To test zapisu i cofnięcia; skutek opisuje „Obserwacja skutku”.

## Obserwacja skutku
Notatnik (11.2605.34.0) uruchamiany od nowa w każdej fazie i zamykany po odczycie (UI Automation, zrzuty), przed zapisem, po zapisie i po cofnięciu.
- **Home** (angielski Windows), 2026-11-07. Wynik: przed zapisem przycisk „Writing tools” jest; po zapisie go nie ma; po cofnięciu jest. Notatnik uruchomił się i działał po 10 s w każdej fazie.
- **Pro** (angielski Windows), 2026-11-07. Ten sam wynik co na Home; po zmianie Notatnik się uruchamia i działa po 10 s.
- Brzmienia: przycisk „Writing tools” / „Narzędzia do pisania” (odczyt po angielsku i po polsku).
- Nie sprawdzono: samych funkcji AI Notatnika poza obecnością przycisku, innych wersji Notatnika niż 11.2605.34.0.
