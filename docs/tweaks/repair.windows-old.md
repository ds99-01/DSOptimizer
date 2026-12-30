# repair.windows-old – Usuń poprzednią instalację Windows

## Werdykt 26H2
Jest w programie jako akcja, ryzyko: ostrożnie (kategoria „Naprawy”, długa naprawa z oknem postępu). Mechanizm zmierzony na VM 26H2 Home i Pro: program obsługi „Previous Installations” Oczyszczania dysku (`cleanmgr /sagerun`) rozpoznaje przygotowany folder `C:\Windows.old` i go usuwa. DSOptimizer nie przejmuje własności plików i nie zmienia ich uprawnień. Przygotowany folder to zwykłe pliki z właścicielem `BUILTIN\Administratorzy`; prawdziwy `Windows.old` po aktualizacji funkcji ma pliki z ACL `TrustedInstaller` i tysiące elementów – ten scenariusz jest **do potwierdzenia na sprzęcie**.

## Co zmienia
1. Gdy działa już proces `dism`, `sfc` albo `cleanmgr`, program odmawia (`Refused`): „Poprzednia operacja serwisowania jeszcze trwa – spróbuj za chwilę.” Nic nie startuje.
2. Brak `<SystemDrive>\Windows.old` = `NotSupported` „Nie ma poprzedniej instalacji Windows – nie ma czego usuwać.” Gdy folderu nie da się sprawdzić (brak dostępu, folder w trakcie usuwania, dysk niegotowy) = `Failed` „Nie udało się sprawdzić folderu … – nic nie zmieniono.”
3. Przed jakimkolwiek zapisem program sprawdza wartość `StateFlags7351` pod każdym podkluczem `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VolumeCaches` (widok 64-bit). Istniejąca wartość (cudze `cleanmgr /sageset:7351` albo przerwany wcześniej przebieg), błąd odczytu albo brak klucza `VolumeCaches\Previous Installations` = `Failed` „… – nic nie zmieniono.”
4. Po potwierdzeniu przebiegu nie da się przerwać: okno nie oferuje „Zatrzymaj”, a wiersz poleceń nie ma zatrzymania. Wycofać się można tylko w oknie potwierdzenia.
5. Krok 1 z 2 „Oczyszczanie dysku”: `StateFlags7351` = DWORD `2` (zaznaczone) **tylko** pod `VolumeCaches\Previous Installations`, potem `%SystemRoot%\System32\cleanmgr.exe /sagerun:7351`, limit czekania 45 min. Program czeka na koniec procesu; czy usunięcie flagi przed jego końcem zmienia wynik – niezmierzone. Własną wartość `StateFlags7351` usuwa zawsze, także po błędzie i po limicie. Nieudane zaznaczenie = `Failed`, cleanmgr nie startuje. Nieudane usunięcie = `Failed` z wpisem „nie przywrócono” (inaczej kolejne uruchomienie odmówi przez punkt 3).
6. Krok 2 z 2 „Sprawdzenie” (odczyt zwrotny):
   - folder nie istnieje = `Executed` „Usunięto poprzednią instalację Windows. Zwolniono: ….” (kod cleanmgr ≠ 0 dopisany jako uwaga; kodów cleanmgr MS nie opisuje);
   - folder istnieje = `Failed` „Folder Windows.old nadal istnieje (zwolniono: …).”;
   - folderu nie da się sprawdzić = `NotConfirmed` z prośbą o sprawdzenie ręczne;
   - po limicie = `NotConfirmed` „Czyszczenie nadal działa w tle – program przestał czekać po 45 min.” i stan folderu; cleanmgr pracuje dalej.

## Źródła
- Test na VM 26H2 Home i Pro (build 26300.9457, pl-PL), 2026-10-22: usunięcie przygotowanego `C:\Windows.old` przez cleanmgr, `StateFlags`, czasy i limity.
- `cleanmgr` (`/sageset:n`, `/sagerun:n`, n = 0–9999): https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/cleanmgr (MS Learn, za pomiarem z 2026-10-22).
- `StateFlagsNNNN` pod `VolumeCaches\<program obsługi>` (0 = niezaznaczone, 2 = zaznaczone): https://learn.microsoft.com/en-us/troubleshoot/windows-server/backup-and-storage/automating-disk-cleanup-tool (MS Learn, za pomiarem).
- Windows.old i brak powrotu po usunięciu („this can't be undone (you won't be able to go back to your previous version of Windows)”; system sam usuwa poprzednią wersję 10 dni po aktualizacji): https://support.microsoft.com/en-us/windows/delete-your-previous-version-of-windows-f8b26680-e083-c710-b757-7567d69dbb74 (Microsoft Support, dostęp 2026-10-23).
- Pliki osobiste w Windows.old po uaktualnieniu z opcją „Nic” („If the Nothing option is selected in the Choose what to keep window when upgrading Windows, personal files aren't migrated to the new installation of Windows. However, the personal files are temporarily saved to the Windows.old folder for 10 days.”; „Example folders that usually contain user files are Documents, Pictures, and Desktop.”): https://support.microsoft.com/en-us/windows/deployment/install-upgrade/retrieve-files-from-the-windows-old-folder-after-a-windows-upgrade (Microsoft Support, dostęp 2026-12-30). O uaktualnieniu z zachowaniem plików strona nie mówi. Resetowanie komputera nie tworzy Windows.old, a po 10 dniach Windows sam usuwa większość zawartości folderu.

## Wartości domyślne na świeżym 26H2
`C:\Windows.old` nie istnieje (pozycja daje `NotSupported`). `VolumeCaches`: 31 programów obsługi, w tym `Previous Installations`, żadnej wartości `StateFlags*` – odczyt 2026-10-22 (Home i Pro).

## Detekcja i undo
Nie dotyczy: `kind=action` bez detekcji i cofnięcia. Skutek potwierdza istnienie folderu po zakończeniu cleanmgr i wolne miejsce przed/po. Usuniętej poprzedniej instalacji nie da się przywrócić.

## Ryzyka i ostrzeżenia
- Windows.old może zawierać stare dokumenty i zdjęcia (po uaktualnieniu bez zachowania plików). Pozycja usuwa cały folder razem z `Users`, bez pytania o pliki, i nie da się ich potem przywrócić.
- `risk=caution`: po usunięciu nie da się wrócić do poprzedniej wersji Windows (Microsoft Support).
- Ostrzeżenia w katalogu: „Windows.old może zawierać twoje stare dokumenty i zdjęcia. Skopiuj je przed usunięciem, bo potem przepadną.” oraz „Po usunięciu nie da się wrócić do poprzedniej wersji Windows. Po potwierdzeniu nie da się przerwać.”
- Uwaga w katalogu: „Oczyszczanie dysku może pracować wiele minut i pokazać na pulpicie własne okno.”
- Czas: folder znika w kilka sekund; Oczyszczanie dysku kończyło pracę po 7 s (testy programu) albo po ok. 11 min (osobny pomiar w sesji użytkownika); przy prawdziwym, dużym Windows.old – niezmierzone. Limit czekania 45 min, po nim cleanmgr pracuje dalej w tle.
- Po potwierdzeniu nie da się przerwać: „Zatrzymaj” jest nieaktywne przez cały przebieg.
- Ustawienie `StateFlags7351` istnieje tylko na czas przebiegu i dotyczy jednego programu obsługi; cudza wartość z tym numerem = odmowa bez zmian.
- Uruchomiony poza sesją użytkownika (sesja 0) cleanmgr usuwa folder, ale nie kończy się w 1200 s; w sesji użytkownika tego problemu nie było. Uruchomienie tej pozycji z sesji 0 – niezmierzone; spodziewany wynik to `NotConfirmed` po 45 min, z folderem już usuniętym.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro, bez sieci: 2026-10-23 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- `repair-windows-old-absent` (świeża VM bez `Windows.old`): `NotSupported`, kod 1, „nie ma czego usuwać”; nie powstała wartość `StateFlags7351`, a cleanmgr nie działał.
- `repair-windows-old` (przygotowany zwykły folder `C:\Windows.old` z plikami testowymi, program na koncie zalogowanego użytkownika): `Executed`; szczegóły w „Obserwacji skutku”.
- **Nie sprawdzono:** prawdziwego `Windows.old` po aktualizacji funkcji, tego, czy w sesji użytkownika pojawia się okno cleanmgr, oraz czy Oczyszczanie dysku usuwa przy tym Windows.old z innych dysków (według Microsoftu `/sagerun` działa na wszystkich dyskach: „All drives on the computer are enumerated and the selected profile runs against each drive.”, strona `cleanmgr` w „Źródłach”, dostęp 2026-12-30).

## Obserwacja skutku
Metoda: osobny pomiar cleanmgr: przygotowany folder 200 MB, `StateFlags7351` tylko pod `Previous Installations`, `cleanmgr /sagerun:7351`, odczyt co 5 s (folder, wolne miejsce, procesy), po przebiegu odczyt wszystkich `VolumeCaches`.
- **Home** (build 26300.9457), 2026-10-22: w sesji użytkownika folder znika w ≤ 5 s, a cleanmgr kończy się sam po 641 s z kodem 0. Poza sesją użytkownika folder też znika w ≤ 5 s i miejsce wraca (+208,8 MB), ale cleanmgr działa do limitu 1200 s. Flaga po każdym przebiegu nieobecna pod 31 kluczami.
- **Pro** (build 26300.9457), 2026-10-22: tak samo; w sesji użytkownika koniec po 665 s z kodem 0.
- Co robi `DismHost` przez ok. 11 min po usunięciu folderu – niezmierzone (wolne miejsce zmienia się w tym czasie o mniej niż 1 MB).
- Test programu, 2026-10-23, Home i Pro: `cleanmgr.exe /sagerun:7351` kończy się **kodem 0 po 7 s**, `Executed` „Usunięto poprzednią instalację Windows. Zwolniono: 158 MB.” (Home) / „… 193 MB.” (Pro). Niezależny odczyt: folderu nie ma, nie ma wartości `StateFlags7351`, cleanmgr nie działa. Drugi przebieg: znowu kod 0 po 7 s, zwolniono 192 MB / 198 MB, a `DismHost` nie pracował w tle. Dlaczego osobny pomiar trwał 641/665 s, a test programu 7 s – **niezmierzone**.
- Prawdziwy `Windows.old` po aktualizacji funkcji (pliki `TrustedInstaller`, kilka–kilkanaście GB, opcja powrotu w Ustawieniach): **do potwierdzenia na sprzęcie** – na VM nie da się go uczciwie odtworzyć bez zmiany ACL.
