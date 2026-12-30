# privacy.toast-backup-reminder – Wyłącz systemowe przypomnienia o kopii zapasowej

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Nie należy do sugerowanych. Zapis jednej wartości dodaje do listy nadawców powiadomień (System > Powiadomienia) systemowego nadawcę przypomnień o kopii zapasowej („Backup settings” w angielskim Windows) z wyłączonym przełącznikiem; test na VM 26H2 (Home i Pro) potwierdził stan przełącznika (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano). Niesugerowana, bo przestają działać przypomnienia o kopii zapasowej.

## Co zmienia
- `HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.BackupReminder` (w silniku `HKU\<SID zalogowanego>`), wartość `Enabled`, **DWord**, ustawiana na `0`; `scope=user`.
- Skutek widoczny w świeżo otwartym oknie Ustawień, bez restartu Eksploratora i bez ponownego logowania.

## Źródła
- Test na VM 26H2 Home i Pro, 2026-11-07 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET) i obserwacja listy nadawców powiadomień w Ustawieniach (UI Automation, zrzuty).
- Win11Debloat: https://github.com/Raphire/Win11Debloat (gałąź master), plik `Regfiles/Disable_Windows_Suggestions.reg`, linie 43–45; dostęp 2026-11-06.
- Brak dokumentacji MS dla tej wartości, dowód: test na VM (obserwacja niżej).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (angielski Windows), 2026-11-07: klucza `Windows.SystemToast.BackupReminder` i wartości `Enabled` **brak** (nadawcy nie ma na liście).

## Detekcja i undo
- Detekcja: `Enabled` = DWORD 0 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala: poprzednią wartość, a gdy jej nie było – usuwa ją razem z kluczem `Windows.SystemToast.BackupReminder`, jeśli utworzyło go apply; `original` z katalogu (`<RemoveEntry>`) to tylko fallback.
- Klucza `Notifications\Settings` na świeżej VM zaraz po zalogowaniu nie było; Windows utworzył go po kilku minutach (w teście na VM razem z pierwszym powiadomieniem systemowym). Gdy istniał przed apply, zostaje po cofnięciu; gdy apply go utworzył i jest pusty, cofnięcie usuwa go razem z kluczem nadawcy.
- Jeśli apply utworzył klucz `Notifications\Settings`, a w chwili cofnięcia są w nim inne wpisy (np. zapisane przez Windows), cofnięcie usuwa wartość i pusty klucz nadawcy, a klucz `Notifications\Settings` zostaje; cofnięcie się udaje, a program zgłasza ostrzeżenie „Klucz … pozostał po cofnięciu (nie jest pusty).”.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=false`: wyłącza jedną kategorię powiadomień, utraty innych funkcji nie zaobserwowano.
- Ostrzeżenie w katalogu: „Przypomnienia o kopii zapasowej przestaną się pojawiać – zostaw je, jeśli nie robisz kopii w inny sposób.”
- Na Pro w innej fazie testu pojawiło się powiadomienie OneDrive „Turn On Windows Backup”. Miało innego nadawcę (OneDrive), nie tę kategorię.
- Polskiego brzmienia nazwy tego nadawcy nie odczytano (nadawca pojawia się dopiero po zapisie, a listę w Ustawieniach oglądano tylko na angielskim Windows), dlatego teksty programu po polsku opisują go bez nazwy.

## Test VM
Windows 11 26H2 (build 26300.9457), pierwsze przebiegi 2026-11-08:
- Polski Pro: **Passed**.
- Angielski Home: pierwszy przebieg dał błąd po cofnięciu zmiany. Przyczyną było założenie testu, nie działanie pozycji: test zakładał, że klucz `Notifications\Settings` istnieje przed zmianą, a na świeżej VM zaraz po zalogowaniu go nie było. Po poprawieniu testu: **Passed**.
- Angielski Pro: ten sam błąd w pierwszym przebiegu. Poprawionego testu na tej wersji nie powtarzano.

## Obserwacja skutku
- **Home** i **Pro** (ten sam wynik), angielski Windows, 2026-11-07. Metoda: lista nadawców na stronie `ms-settings:notifications` w świeżym oknie Ustawień (UI Automation, zrzuty). Wynik: przed zapisem nadawcy „Backup settings” na liście brak; po zapisie jest, przełącznik wyłączony; po cofnięciu znowu go brak (dowód: stan przełącznika w Ustawieniach, treści nie obserwowano).
- Nie sprawdzono: samego przypomnienia o kopii zapasowej od tego nadawcy; skutek jest pośredni (stan nadawcy na liście).
