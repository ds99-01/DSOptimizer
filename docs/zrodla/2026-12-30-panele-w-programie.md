# Panele i dwie akcje kliknięte w oknie programu (2026-12-30)

Windows 11 Pro 26H2, build 26300.10251, angielski, maszyna wirtualna. Program 4.0.9 (kompilacja z tego samego kodu, nie plik z wydania) w sesji zalogowanego użytkownika z uprawnieniami
administratora, jak po zgodzie UAC. Skrypt klikał myszą znacznik uruchomienia w wierszu pozycji na stronie „Repairs and tools”.

## Panele

15 z 15 paneli otworzyło okno, każde w niecałą sekundę. W dzienniku programu „Done”, 0 błędów.

| Pozycja | Okno | Klasa | Proces |
|---|---|---|---|
| `panels.computer-management` | Computer Management | `MMCMainFrame` | `mmc.exe` |
| `panels.control-panel` | Control Panel | `CabinetWClass` | `explorer.exe` |
| `panels.date-time` | Date and Time | `#32770` | `rundll32.exe` |
| `panels.devices-printers` | Devices and Printers - File Explorer | `CabinetWClass` | `explorer.exe` |
| `panels.firewall` | Windows Defender Firewall | `CabinetWClass` | `explorer.exe` |
| `panels.mouse` | Mouse Properties | `#32770` | `rundll32.exe` |
| `panels.network-connections` | Network Connections | `CabinetWClass` | `explorer.exe` |
| `panels.power-options` | Power Options | `CabinetWClass` | `explorer.exe` |
| `panels.programs-features` | Programs and Features | `CabinetWClass` | `explorer.exe` |
| `panels.region` | Region | `#32770` | `rundll32.exe` |
| `panels.security-maintenance` | Security and Maintenance | `CabinetWClass` | `explorer.exe` |
| `panels.sound` | Sound | `#32770` | `rundll32.exe` |
| `panels.system-properties` | System Properties | `#32770` | `SystemPropertiesComputerName.exe` |
| `panels.system-restore` | System Restore | `#32770` | `rstrui.exe` |
| `panels.visual-effects` | Performance Options | `#32770` | `SystemPropertiesPerformance.exe` |

Kreator przywracania systemu pokazał, że ochrona systemu jest wyłączona; dalej nie klikano.

## „Właściwości systemu” i „Opcje wydajności” naraz

- Przy otwartych „Opcjach wydajności” kliknięcie „Właściwości systemu” w programie daje „Done – Started control.exe”, a przez 15 s nie pojawia się okno.
- Bez programu jest tak samo: `control.exe sysdm.cpl`, `SystemPropertiesComputerName.exe` i `SystemPropertiesAdvanced.exe` kończą się od razu, bez okna.
- Przy otwartych „Właściwościach systemu” nie otwierają się „Opcje wydajności” (uruchomione wprost, nie z programu).
- `control.exe` zwraca 1 i z oknem, i bez niego; pozostałe zwracają 0 także bez okna.
- Po zamknięciu pierwszego okna panel z programu otwiera się normalnie.

## Akcje

Obie najpierw pokazały okno potwierdzenia, a po kliknięciu „Run” wykonały się.

| Pozycja | Wynik |
|---|---|
| `repair.store` | „Done – Microsoft Store package registered again…”, wersja 22611.1401.10.0, stan pakietu `Ok`. Samego Sklepu nie uruchamiano (bez sieci). |
| `tools.restart-explorer` | „Done – File Explorer restarted by winlogon”; pasek zadań i pulpit wróciły, okno programu zostało. |

## Czego nie sprawdzono

Home i polskiego Windows: pozycje kliknięto tylko na Pro po angielsku.
