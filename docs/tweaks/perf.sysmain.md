# perf.sysmain – Wyłącz usługę SysMain (Superfetch)

## Werdykt 26H2
Jest w programie jako ustawienie, ryzyko: eksperymentalne. Mechanizm (typ startu usługi plus zatrzymanie) jest zwykły i w pełni odwracalny, ale Microsoft nie podaje żadnego skutku wyłączenia ani korzyści („No guidance”). Opis i ostrzeżenia nie obiecują przyspieszenia; to, czy pozycja ma sens, decyduje użytkownik.

## Co zmienia
- Usługa `SysMain` (nazwa wyświetlana „Superfetch”): typ startu `Automatic` -> `Disabled`, a działająca usługa jest zatrzymywana (`services[]`: `{ name: "SysMain", startType: "Disabled", stop: true, original: "Automatic" }`). `scope=machine`, API usług w C# (`ChangeServiceConfig`), bez skryptu i bez zapisu w rejestrze przez tweak.
- Bez `requiresReboot`: zmiana typu startu i zatrzymanie działają od razu (na VM stop przeszedł bez restartu). Stanu po restarcie nie sprawdzano.
- Silnik zatrzymuje usługę bez wymuszania. Gdy zatrzymanie jest odrzucone (działają usługi zależne albo upłynął czas), apply kończy się błędem, a typ startu wraca do poprzedniego (`FailedRolledBack`). Na świeżej VM SysMain nie ma usług zależnych, więc ta ścieżka jest pokryta tylko testem jednostkowym, bez prawdziwej usługi. Przy upływie czasu usługa jest zwykle w stanie `StopPending`, więc przywrócenie typu startu się uda, ale ponowne uruchomienie usługi zwykle się nie uda i wynik to raczej `FailedRollbackIncomplete` niż `FailedRolledBack` (nie sprawdzano na VM).

## Źródła
- https://learn.microsoft.com/en-us/windows-server/security/windows-services/security-guidelines-for-disabling-system-services-in-windows-server – MS (Windows Server 2016), dostęp 2026-10-18 (updated_at 2026-02-16): tabela „Superfetch”, usługa SysMain, opis „Maintains and improves system performance over time.”, typ startu Manual, rekomendacja „No guidance”. To dokumentacja serwerowa; dla klienta 26H2 MS nie podaje typu startu ani skutków.
- https://learn.microsoft.com/en-us/answers/questions/3827250/how-to-disable-sysmain – MS Q&A (odpowiedź społeczności z 2021-09-01, nie dokumentacja MS), dostęp 2026-10-18: potwierdza tylko, że zmiana typu startu przez menedżera usług to zwykły sposób. Ten sam wątek zgłasza, że edytowana w rejestrze wartość „wracała do 3”; niepotwierdzone przez MS.
- Wyszukiwanie w domenach MS (learn, support, techcommunity) nie zwróciło strony MS o SysMain na kliencie.
- Odczyt VM 26H2 Home i Pro, 2026-10-18.

## Wartości domyślne na świeżym 26H2
Odczyt z VM Home i Pro (build 26300.9457), 2026-10-18 (Home = Pro):
- `Win32_Service`: `StartMode` = **Auto**, `State` = **Running**, `DelayedAutoStart` = **false**; rejestr `Services\SysMain\Start` = **DWORD 2**, brak wartości `DelayedAutoStart`. Strona serwerowa MS (Manual) nie odpowiada klientowi 26H2.
- Usługi zależne: **brak**. SysMain zależy od `rpcss` i `fileinfo` (obie działają).
- Ten sam cykl wykonany ręcznie cmdletami, nie programem: `Set-Service -StartupType Disabled` -> Disabled (`Start` = 4), `Stop-Service` bez `-Force` -> Stopped, `Set-Service -StartupType Automatic` i uruchomienie -> Auto + Running, czyli stan jak na początku.
- Nie rozstrzygnięto: stan po restarcie, reset typu startu przez Windows Update.

## Detekcja i undo
- Detekcja: tylko typ startu z API usług; `Disabled` -> `Applied`, każdy inny -> `NotApplied`, brak usługi -> `NotApplicable`. Stan „działa/zatrzymana” nie bierze udziału w detekcji, więc `Applied` nie dowodzi, że usługa stoi (to sprawdza test na VM).
- Undo: snapshot z journala (istnienie, typ startu, czy działała). Przywraca typ startu i uruchamia usługę tylko wtedy, gdy działała przed apply; usługa, która stała (Manual), dalej stoi. Fallback `original` = `Automatic` (zmierzone na VM), bez opóźnionego startu.

## Ryzyka i ostrzeżenia
- `risk=experimental`.
- Ostrzeżenie w katalogu: „Według Microsoftu ta usługa poprawia wydajność systemu. Microsoft nie podaje skutków jej wyłączenia.”
- Tabela usług MS mówi „No guidance”, a korzyść nie jest zmierzona. Działające usługi zależne mogą zablokować zatrzymanie; wtedy zmiana jest wycofywana.
- Opis z poprzedniej wersji obiecywał poprawę na NVMe i mniejsze zużycie CPU. Żadnego z tych twierdzeń nie potwierdza źródło MS, więc nie wchodzą do katalogu.

## Test VM
Windows 11 26H2 (build 26300.9457), Home i Pro: 2026-10-18 (polski Windows) i 2026-11-05 (polski i angielski Windows): **Passed** na każdej wersji.
- Szczegóły z 2026-10-18, tak samo na Home i Pro: przed zmianą `NotApplied`; po zastosowaniu `Applied`, usługa zatrzymana, typ startu `Disabled`; po cofnięciu `NotApplied`, usługa znowu działa, a typ startu to `Auto`, jak przed zmianą.
- **Nie sprawdzono:** skutku na wydajność, stanu po restarcie, trwałości ustawienia po Windows Update (aktualizacja może przywrócić usługę), ścieżki z działającymi usługami zależnymi (pokryta tylko testem jednostkowym, bez prawdziwej usługi).
