# privacy.start-track-progs – Wyłącz poprawianie wyników Start i wyszukiwania

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: ostrożnie. Przełącznik „Popraw wyniki uruchamiania i wyszukiwania” (strona `ms-settings:privacy-general`) zmienia się zapisem jednej wartości; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika, a pole „Pokaż najczęściej używane aplikacje” (Personalizacja > Start) robi się nieaktywne (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced` (w silniku `HKU\<SID zalogowanego>`), wartość `Start_TrackProgs`, **DWord**, ustawiana na `0`; `scope=user`.
- Mechanizm przełącznika `SystemSettings_Privacy_StoreAppUsage_ToggleSwitch` z różnicy rejestru na VM: wyłączenie zapisuje `Start_TrackProgs` = 0, włączenie zapisuje 1. Na czystej VM wartości nie ma, a przełącznik jest włączony.
- Przełącznik w świeżym oknie Ustawień jest wyłączony od razu, bez restartu.
- Skutek uboczny: pole „Pokaż najczęściej używane aplikacje” w Personalizacja > Start jest po zapisie nieaktywne, więc listy najczęściej używanych aplikacji nie da się włączyć.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-11-07 (build 26300.9457, nieaktywowany Windows, konto lokalne, bez sieci): zapis przez API rejestru (.NET), różnica rejestru po przełączeniu przełącznika w obie strony i obserwacja w Ustawieniach (UI Automation, zrzuty).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (gałąź master), plik `Regfiles/Disable_Telemetry.reg`, linie 25–27; dostęp 2026-11-06.
- WinUtil: https://github.com/ChrisTitusTech/winutil (gałąź main), plik `config/tweaks.json`, linia 543; dostęp 2026-11-06.
- privacy.sexy: https://github.com/undergroundwires/privacy.sexy (gałąź master), plik `src/application/collections/windows.yaml`, linia 7792; dostęp 2026-11-06.
- Microsoft Support, „General privacy settings in Windows”, Windows 11: https://support.microsoft.com/en-us/windows/privacy/general-privacy-settings-in-windows (dostęp 2026-12-30): „Let Windows improve Start and search results by tracking app launches”, „Windows can personalize your Start menu based on the apps that you launch.” Strona opisuje przełącznik, a nie wartość rejestru.
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (angielski Windows), 2026-11-07: klucz `Explorer\Advanced` istnieje, `Start_TrackProgs` **brak** (przełącznik włączony; pole „Pokaż najczęściej używane aplikacje” wyłączone, ale aktywne).

## Detekcja i undo
- Detekcja: `Start_TrackProgs` = DWORD 0 -> `Applied`; brak wartości lub inna wartość (także 1 zapisane przez przełącznik) -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = jej usunięcie, 1 = przełącznik włączony); `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucz `Explorer\Advanced` istniał przed apply i zostaje.

## Ryzyka i ostrzeżenia
- `risk=caution`, `suggested=false`: pozycja nie jest sugerowana, bo wyłącza funkcję „Pokaż najczęściej używane aplikacje”. Po zapisie pole „Pokaż najczęściej używane aplikacje” jest nieaktywne (Home i Pro), czyli lista najczęściej używanych aplikacji w Start przestaje być dostępna; po cofnięciu pole znowu jest aktywne.
- Ostrzeżenie w katalogu: „W ustawieniach menu Start nie da się już włączyć pola „Pokaż najczęściej używane aplikacje”.”

## Test VM
Windows 11 26H2 (build 26300.9457), 2026-11-08: **Passed** na angielskim Home, angielskim Pro i polskim Pro (zastosowanie i cofnięcie).

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), angielski Windows, 2026-11-07. Metoda: strony `ms-settings:privacy-general` i `ms-settings:personalization-start` w świeżym oknie Ustawień (UI Automation, zrzuty), przełącznik „Improve Start and search results” („Popraw wyniki uruchamiania i wyszukiwania” w polskim Windows) i pole „Show most used apps” („Pokaż najczęściej używane aplikacje”). Wynik (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano):
  - przed zapisem: przełącznik włączony (wartości brak), „Show most used apps” wyłączone i aktywne,
  - po zapisie: przełącznik wyłączony, „Show most used apps” wyłączone i nieaktywne,
  - po cofnięciu: przełącznik włączony, „Show most used apps” wyłączone i aktywne.
- Cofnięcie w teście przywróciło wartość 1, bo przed zapisem pozycji przełącznik był już raz przełączany w obie strony. Stan „brak wartości = przełącznik włączony” widać w odczycie sprzed przełączania.
- Nie sprawdzono: samych wyników w menu Start i w wyszukiwaniu ani listy najczęściej używanych aplikacji z włączonym polem.
