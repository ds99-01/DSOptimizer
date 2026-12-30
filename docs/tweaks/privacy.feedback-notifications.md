# privacy.feedback-notifications – Wyłącz powiadomienia o opiniach

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: bezpieczne. Test na VM 26H2 (Home i Pro) pokazał zmianę stanu strony „Diagnostyka i opinie” w Ustawieniach (baner, lista „Częstotliwość opinii” znika). Samych powiadomień o opinie nie obserwowano.

## Co zmienia
- `HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection`, wartość `DoNotShowFeedbackNotifications`, **DWord**, ustawiana na `1`; `scope=machine`.
- Klucz `DataCollection` **istnieje na świeżej instalacji**; undo usuwa tylko wartość, klucz zostaje (sprawdza to test na VM, warunek `KeyPresentAfterUndo`).
- Wspólny klucz z `privacy.diagnostic-data-required`; pozycje są niezależne.

## Źródła
- Dokumentacja MS: polityka `Experience/DoNotShowFeedbackNotifications` (Windows 10 1607+; „użytkownicy nie będą widzieć powiadomień o opiniach w aplikacji Windows Feedback”), GPO „Do not show feedback notifications”, rejestr z „Manage connections…”: `HKLM\Software\Policies\Microsoft\Windows\DataCollection\DoNotShowFeedbackNotifications` = 1.
- Test na VM 26H2 Home i Pro, 2026-10-21 (build 26300.9457, nieaktywowany Windows, konto lokalne): zapis przez API rejestru (.NET `RegistryKey`) i obserwacja w Ustawieniach (UI Automation, zrzuty).

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (polski Windows), 2026-10-21: klucz `DataCollection` istnieje, `DoNotShowFeedbackNotifications` **brak wartości** (lista „Częstotliwość opinii” widoczna).

## Detekcja i undo
- Detekcja: `DoNotShowFeedbackNotifications` = DWORD 1 -> `Applied`; brak wartości lub inna wartość -> `NotApplied`.
- Undo przywraca snapshot sprzed zmiany z journala (brak wartości = usunięcie wartości, klucz zostaje); `original` = `<RemoveEntry>` to tylko fallback.

## Ryzyka i ostrzeżenia
- `risk=safe`, `suggested=true`.
- Bez ostrzeżeń w katalogu. Napis o organizacji w programie (`organizationNotice` = `settings`): „W Ustawieniach pojawi się napis, że niektórymi ustawieniami zarządza organizacja.” Dowód: stan strony w Ustawieniach, samych powiadomień nie obserwowano.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-21 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-21, Home i Pro: przed zmianą `NotApplied`, po zastosowaniu `Applied`, po cofnięciu `NotApplied`. Stan po zastosowaniu potwierdził niezależny odczyt. Klucz `DataCollection` został po cofnięciu, a wartości `DoNotShowFeedbackNotifications` po cofnięciu nie ma.

## Obserwacja skutku
- **Home** (polski Windows), 2026-10-21. Metoda: UI Automation Ustawień (Diagnostyka i opinie) i zrzuty po zapisie przez API rejestru. Wynik: baner „zarządza organizacja”, lista „Częstotliwość opinii” znika ze strony; samych powiadomień nie obserwowano. Po cofnięciu lista wraca, baner znika.
- **Pro** (polski Windows), 2026-10-21. Ta sama metoda i ten sam wynik.
