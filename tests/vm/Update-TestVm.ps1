<#
Instrukcja uruchomienia:
    Sesja PowerShell uruchomiona jako administrator, na hoście z Hyper-V. VM utworzona przez New-TestVm.ps1, wyłączona.
    Nowy checkpoint z bieżącymi aktualizacjami (zwykle 1-2 godziny, limit -TimeoutMinutes, domyślnie 180):
        .\tests\vm\Update-TestVm.ps1 -VmName DSO-EN-Pro -CheckpointName aktualna-2026-12-28
    Potem runner i smoke na tym checkpoincie:
        .\tests\vm\Invoke-VmTests.ps1 -VmName DSO-EN-Pro -CheckpointName aktualna-2026-12-28
    Usunięcie niepotrzebnego checkpointu:
        .\tests\vm\Update-TestVm.ps1 -VmName DSO-EN-Pro -CheckpointName aktualna-2026-12-28 -Remove
Opis działania:
    Świeża VM ('czysta-26H2') nie ma aktualizacji, które mają prawdziwe komputery, więc przebieg tylko na niej nie pokazuje,
    czy program działa na bieżącym Windows. Skrypt przywraca -BaseCheckpoint, podłącza kartę do 'Default Switch' i w VM instaluje
    wszystko, co znajdzie Windows Update (IsInstalled=0 and IsHidden=0 and Type='Software'), jako SYSTEM z zadania Harmonogramu, bo
    przez zdalną sesję Windows Update nie pozwala instalować. Potem restart i kolejne wyszukiwanie, najwyżej 5 rund.
    Checkpoint powstaje tylko, gdy ostatnie wyszukiwanie się udało i zwróciło 0, a Windows nie czeka na restart. Przed nim: odłączenie
    karty, gotowość z zalogowanym 'dso', usunięcie plików skryptu z VM i zwykłe wyłączenie, bo runner oczekuje checkpointu wyłączonej VM.
    Na końcu, także po błędzie, VM wraca do -BaseCheckpoint, wyłączona i z odłączoną kartą. Wypisuje build (CurrentBuild.UBR) i listę KB.
    Odmawia bez ruszania VM, gdy VM nie jest wyłączona (może na niej trwać inny przebieg), checkpoint o tej nazwie już istnieje, nie ma
    bazy albo nazwa VM jest spoza Get-DsoVmDefinitions. 'czysta-26H2' nigdy nie jest usuwany ani nadpisywany.
    Kod wyjścia: 0 = checkpoint utworzony (albo usunięty przy -Remove), 1 = błąd.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$VmName,
    [string]$BaseCheckpoint = 'czysta-26H2',
    [Parameter(Mandatory)][string]$CheckpointName,
    [switch]$Remove,
    [ValidateRange(10, 720)][int]$TimeoutMinutes = 180
)

Import-Module (Join-Path $PSScriptRoot 'modules\VmCommon.psm1')
Import-Module (Join-Path $PSScriptRoot 'modules\VmHost.psm1')
Import-Module (Join-Path $PSScriptRoot 'explore\ExploreCommon.psm1') -Force

# ---------------------------------------------------------------------------------------------------------------------
# Funkcje wysyłane do VM (wołają tylko siebie nawzajem i cmdlety systemowe).
# ---------------------------------------------------------------------------------------------------------------------

function Assert-UpdateInsideVm {
    # Ostatni bezpiecznik: instalacja aktualizacji i restart tylko w VM DSO z listy Get-DsoVmDefinitions, nigdy na hoście ani w testach.
    [CmdletBinding()]
    param([string]$ComputerName = $env:COMPUTERNAME)
    if ($env:DSO_VM_TESTS_MOCK_ONLY) { throw 'Tryb DSO_VM_TESTS_MOCK_ONLY: aktualizacja VM nie może działać w testach na mockach.' }
    if (@('DSO-EN-HOME', 'DSO-EN-PRO', 'DSO-PL-PRO', 'DSO-PL-HOME') -notcontains ([string]$ComputerName).ToUpperInvariant()) {
        throw "Aktualizacja działa tylko w VM DSO (ten komputer: '$ComputerName'); nic nie zostało uruchomione."
    }
}

function Test-UpdateRebootRequired {
    [CmdletBinding()]
    [OutputType([bool])]
    param()
    return (Test-Path -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired')
}

function Invoke-UpdateGuestRound {
    # Jedna runda: wyszukanie, pobranie i instalacja. Obiekty COM podaje wołający (treść zadania), dzięki czemu testy używają atrap.
    # Wynik zawsze trafia do <Directory>\round-<N>.json. Found = $null znaczy „nie wiadomo” (nieudane wyszukiwanie), nigdy zero.
    [CmdletBinding()]
    param(
        $UpdateSession,
        $DownloadList,
        $InstallList,
        [Parameter(Mandatory)][int]$Round,
        [Parameter(Mandatory)][string]$Directory,
        # Zaraz po podłączeniu karty sieć jeszcze nie działa, więc wyszukiwanie jest ponawiane.
        [int]$SearchAttempts = 10,
        [int]$SearchDelaySeconds = 30
    )
    Assert-UpdateInsideVm
    $Log = Join-Path $Directory "round-$Round.log"
    $Out = [ordered]@{ Round = $Round; Found = $null; Updates = @(); Download = $null; Install = $null; RebootRequired = $true; Error = $null }
    try {
        $Searcher = $UpdateSession.CreateUpdateSearcher()
        $Search = $null
        for ($Attempt = 1; $null -eq $Search; $Attempt++) {
            Add-Content -LiteralPath $Log -Value "$(Get-Date -Format 'HH:mm:ss') wyszukiwanie, próba $Attempt" -Encoding UTF8
            try {
                $Result = $Searcher.Search("IsInstalled=0 and IsHidden=0 and Type='Software'")
                # 2 = orcSucceeded; inny kod może nieść pustą listę, która udawałaby „brak aktualizacji”.
                if ([int]$Result.ResultCode -ne 2) { throw "wyszukiwanie zwróciło kod $([int]$Result.ResultCode)" }
                $Search = $Result
            }
            catch {
                Add-Content -LiteralPath $Log -Value "  $($_.Exception.Message)" -Encoding UTF8
                if ($Attempt -ge $SearchAttempts) { throw }
                Start-Sleep -Seconds $SearchDelaySeconds
            }
        }
        $Found = @(foreach ($Update in $Search.Updates) { $Update })
        $Out.Found = $Found.Count
        $Out.Updates = @($Found | ForEach-Object {
                [pscustomobject]@{ Title = [string]$_.Title; Kb = (@($_.KBArticleIDs | ForEach-Object { [string]$_ }) -join ','); Downloaded = $false; ResultCode = $null; HResult = $null }
            })
        if ($Found.Count -gt 0) {
            foreach ($Update in $Found) {
                if (-not $Update.EulaAccepted) { $Update.AcceptEula() }
                $null = $DownloadList.Add($Update)
            }
            Add-Content -LiteralPath $Log -Value "$(Get-Date -Format 'HH:mm:ss') pobieranie: $($Found.Count)" -Encoding UTF8
            $Downloader = $UpdateSession.CreateUpdateDownloader()
            $Downloader.Updates = $DownloadList
            $Download = $Downloader.Download()
            $Out.Download = '{0} 0x{1:X8}' -f [int]$Download.ResultCode, [int]$Download.HResult
            $Positions = @()
            for ($I = 0; $I -lt $Found.Count; $I++) {
                if (-not $Found[$I].IsDownloaded) { continue }
                $Out.Updates[$I].Downloaded = $true
                $Positions += $I
                $null = $InstallList.Add($Found[$I])
            }
            if ($Positions.Count -gt 0) {
                Add-Content -LiteralPath $Log -Value "$(Get-Date -Format 'HH:mm:ss') instalacja: $($Positions.Count)" -Encoding UTF8
                $Installer = $UpdateSession.CreateUpdateInstaller()
                $Installer.Updates = $InstallList
                $Install = $Installer.Install()
                $Out.Install = '{0} 0x{1:X8}' -f [int]$Install.ResultCode, [int]$Install.HResult
                for ($J = 0; $J -lt $Positions.Count; $J++) {
                    $Item = $Install.GetUpdateResult($J)
                    $Out.Updates[$Positions[$J]].ResultCode = [int]$Item.ResultCode
                    $Out.Updates[$Positions[$J]].HResult = '0x{0:X8}' -f [int]$Item.HResult
                }
            }
        }
    }
    catch {
        $Base = $_.Exception.GetBaseException()
        $Out.Error = '0x{0:X8} {1}' -f $Base.HResult, $Base.Message
    }
    try { $Out.RebootRequired = Test-UpdateRebootRequired } catch { $Out.Error = (@($Out.Error, $_.Exception.Message) | Where-Object { $_ }) -join ' | ' }
    # Zapis przez plik tymczasowy: host nigdy nie przeczyta połowy JSON.
    $File = Join-Path $Directory "round-$Round.json"
    [System.IO.File]::WriteAllText("$File.tmp", ($Out | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))
    Move-Item -LiteralPath "$File.tmp" -Destination $File -Force
}

function Start-UpdateGuestRound {
    # Zapis treści zadania i start jako SYSTEM; zadanie bez limitu czasu, bo przerwana instalacja psuje Windows.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][int]$Round,
        [Parameter(Mandatory)][string]$Directory,
        [Parameter(Mandatory)][string]$TaskScript
    )
    Assert-UpdateInsideVm
    $null = [System.IO.Directory]::CreateDirectory($Directory)
    $File = Join-Path $Directory 'update.ps1'
    [System.IO.File]::WriteAllText($File, $TaskScript, (New-Object System.Text.UTF8Encoding($true)))
    $Action = New-ScheduledTaskAction -Execute (Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe') -Argument "-NoProfile -ExecutionPolicy Bypass -File $File -Round $Round -Directory $Directory"
    $Principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest
    $Settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero)
    $null = Register-ScheduledTask -TaskName 'DSO-Update' -Action $Action -Principal $Principal -Settings $Settings -Force -ErrorAction Stop
    Start-ScheduledTask -TaskName 'DSO-Update' -ErrorAction Stop
}

function Read-UpdateGuestRound {
    # Stan rundy (tylko odczyt): wynik JSON, gdy jest, stan zadania i ostatnia linia logu.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][int]$Round,
        [Parameter(Mandatory)][string]$Directory
    )
    $Json = $null
    $Line = $null
    $File = Join-Path $Directory "round-$Round.json"
    $Log = Join-Path $Directory "round-$Round.log"
    if ([System.IO.File]::Exists($File)) { $Json = [System.IO.File]::ReadAllText($File, [System.Text.Encoding]::UTF8) }
    if ([System.IO.File]::Exists($Log)) { $Line = [string](Get-Content -LiteralPath $Log -Tail 1 -Encoding UTF8) }
    return [pscustomobject]@{ Json = $Json; TaskState = [string](Get-ScheduledTask -TaskName 'DSO-Update' -ErrorAction SilentlyContinue).State; LastLine = $Line }
}

function Get-UpdateGuestBootTicks {
    [CmdletBinding()]
    [OutputType([long])]
    param()
    return (Get-CimInstance -ClassName Win32_OperatingSystem -ErrorAction Stop).LastBootUpTime.ToUniversalTime().Ticks
}

function Restart-UpdateGuest {
    [CmdletBinding()]
    param()
    Assert-UpdateInsideVm
    Restart-Computer -Force
}

function Get-UpdateGuestSummary {
    [CmdletBinding()]
    param()
    $Version = Get-ItemProperty -LiteralPath 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -ErrorAction Stop
    return [pscustomobject]@{
        Build          = "$($Version.CurrentBuild).$($Version.UBR)"
        HotFixes       = @(Get-CimInstance -ClassName Win32_QuickFixEngineering -ErrorAction Stop | ForEach-Object { [string]$_.HotFixID })
        RebootRequired = (Test-UpdateRebootRequired)
    }
}

function Clear-UpdateGuest {
    # Checkpoint ma być zwykłym zaktualizowanym Windows, bez zadania i plików tego skryptu. Ponowienie po zerwanej sesji jest bezpieczne.
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Directory)
    Assert-UpdateInsideVm
    if (Get-ScheduledTask -TaskName 'DSO-Update' -ErrorAction SilentlyContinue) { Unregister-ScheduledTask -TaskName 'DSO-Update' -Confirm:$false -ErrorAction Stop }
    if (Test-Path -LiteralPath $Directory) { Remove-Item -LiteralPath $Directory -Recurse -Force -ErrorAction Stop }
}

# ---------------------------------------------------------------------------------------------------------------------
# Strona hosta.
# ---------------------------------------------------------------------------------------------------------------------

function Get-UpdateRemoteScript {
    # Definicje funkcji VM jako tekst (FunctionInfo pobrane tu, w zasięgu skryptu).
    [CmdletBinding()]
    [OutputType([string])]
    param()
    $Names = @('Assert-UpdateInsideVm', 'Test-UpdateRebootRequired', 'Invoke-UpdateGuestRound', 'Start-UpdateGuestRound', 'Read-UpdateGuestRound',
        'Get-UpdateGuestBootTicks', 'Restart-UpdateGuest', 'Get-UpdateGuestSummary', 'Clear-UpdateGuest')
    return (ConvertTo-ExploreRemoteScript -Command @($Names | ForEach-Object { Get-Command -Name $_ -CommandType Function -ErrorAction Stop }))
}

function Get-UpdateTaskScript {
    # Plik uruchamiany w VM przez zadanie Harmonogramu: te same definicje i jedyne miejsce tworzenia obiektów Windows Update.
    [CmdletBinding()]
    [OutputType([string])]
    param()
    return @"
param([Parameter(Mandatory)][int]`$Round, [Parameter(Mandatory)][string]`$Directory)
`$ErrorActionPreference = 'Stop'
$(Get-UpdateRemoteScript)

Assert-UpdateInsideVm
`$UpdateSession = New-Object -ComObject Microsoft.Update.Session
`$DownloadList = New-Object -ComObject Microsoft.Update.UpdateColl
`$InstallList = New-Object -ComObject Microsoft.Update.UpdateColl
Invoke-UpdateGuestRound -UpdateSession `$UpdateSession -DownloadList `$DownloadList -InstallList `$InstallList -Round `$Round -Directory `$Directory
"@
}

function Assert-UpdateCheckpointName {
    # Bez wieloznaczników: Remove-VMSnapshot -Name '*' usunąłby wszystkie checkpointy.
    [CmdletBinding()]
    param(
        [AllowEmptyString()][string]$CheckpointName,
        [Parameter(Mandatory)][string]$BaseCheckpoint
    )
    if ($CheckpointName -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]*\z') { throw "-CheckpointName '$CheckpointName': dozwolone litery, cyfry, kropka, _ i -." }
    if ($CheckpointName -ieq 'czysta-26H2' -or $CheckpointName -ieq $BaseCheckpoint) { throw "-CheckpointName '$CheckpointName' to checkpoint bazowy; podaj inną nazwę." }
}

function Assert-UpdateVmOff {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$VmName)
    $State = [string](Get-VM -Name $VmName -ErrorAction Stop).State
    if ($State -ne 'Off') { throw "VM '$VmName' jest w stanie '$State', a nie 'Off'. Może trwać na niej inny przebieg, więc nic nie zostało zmienione." }
}

function Get-UpdateElapsedSeconds {
    [CmdletBinding()]
    [OutputType([int])]
    param($Watch)
    return [int]$Watch.Elapsed.TotalSeconds
}

function Get-UpdateSecondsLeft {
    # Czas do limitu całego przebiegu; po limicie wyjątek.
    [CmdletBinding()]
    [OutputType([int])]
    param([Parameter(Mandatory)][hashtable]$Connection)
    $Left = [int]$Connection.LimitSeconds - (Get-UpdateElapsedSeconds -Watch $Connection.Watch)
    if ($Left -le 0) { throw "VM '$($Connection.VmName)': minął limit $([int]($Connection.LimitSeconds / 60)) min; checkpoint nie powstał." }
    return $Left
}

function Connect-UpdateVm {
    # Nowa sesja po gotowości VM (zalogowany dso). Podczas konfigurowania aktualizacji przy starcie PowerShell Direct odmawia dłużej,
    # niż czeka pojedyncze Wait-VmReady, więc zwykły błąd ponawiamy do limitu; błąd uwierzytelnienia nigdy (blokada konta).
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Connection)
    if ($null -ne $Connection.Session) { Remove-PSSession -Session $Connection.Session -ErrorAction SilentlyContinue; $Connection.Session = $null }
    while ($true) {
        $Left = Get-UpdateSecondsLeft -Connection $Connection
        try {
            $Connection.Session = Wait-VmReady -VmName $Connection.VmName -Credential $Connection.Credential -TimeoutSeconds ([math]::Min(1200, $Left))
            return
        }
        catch {
            if (Test-VmAuthFailure -Exception $_.Exception) { throw }
            Write-Host "$(Get-Date -Format 'HH:mm:ss') VM jeszcze niegotowa: $($_.Exception.Message)"
            Start-Sleep -Seconds 30
        }
    }
}

function Invoke-UpdateGuest {
    # Jedna funkcja z Get-UpdateRemoteScript w VM. Zerwana sesja (Windows sam się zrestartował): nowe połączenie i ponowienie, razem 3 próby.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Connection,
        [Parameter(Mandatory)][string]$Name,
        [hashtable]$Arguments = @{},
        [switch]$NoRetry
    )
    Assert-DsoVmLiveAllowed
    $Remote = {
        param([string]$Definitions, [string]$Function, [hashtable]$Parameters)
        $ErrorActionPreference = 'Stop'
        . ([scriptblock]::Create($Definitions))
        & $Function @Parameters
    }
    for ($Attempt = 1; ; $Attempt++) {
        try { return (Invoke-Command -Session $Connection.Session -ScriptBlock $Remote -ArgumentList @($Connection.Definitions, $Name, $Arguments) -ErrorAction Stop) }
        catch {
            if ($NoRetry -or $Attempt -ge 3) { throw }
            Write-Host "$(Get-Date -Format 'HH:mm:ss') ${Name}: $($_.Exception.Message); łączę się ponownie"
            Connect-UpdateVm -Connection $Connection
        }
    }
}

function Restart-UpdateVm {
    # Restart potwierdzony późniejszym czasem startu: zamykanie z aktualizacjami trwa minuty i stara instancja nadal odpowiada.
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Connection)
    $Before = [long](Invoke-UpdateGuest -Connection $Connection -Name 'Get-UpdateGuestBootTicks')
    # Restart zrywa sesję, więc błąd wywołania jest spodziewany; o restarcie rozstrzyga czas startu.
    try { $null = Invoke-UpdateGuest -Connection $Connection -Name 'Restart-UpdateGuest' -NoRetry } catch { $null = $_ }
    $null = Wait-VmHeartbeatDrop -VmName $Connection.VmName -TimeoutSeconds 600
    while ($true) {
        Connect-UpdateVm -Connection $Connection
        $Now = [long](Invoke-UpdateGuest -Connection $Connection -Name 'Get-UpdateGuestBootTicks')
        # 10 s zapasu: synchronizacja zegara potrafi przesunąć czas startu tej samej instancji.
        if ($Now -gt $Before + 10 * [TimeSpan]::TicksPerSecond) { return }
        Start-Sleep -Seconds 15
    }
}

function Invoke-UpdateRound {
    # Start rundy i odpytywanie co 20 s. Zadanie bez wyniku (np. Windows zrestartował się sam) = Found puste, więc runda się powtórzy.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][hashtable]$Connection,
        [Parameter(Mandatory)][int]$Round
    )
    $Where = @{ Round = $Round; Directory = 'C:\dso-update' }
    $null = Invoke-UpdateGuest -Connection $Connection -Name 'Start-UpdateGuestRound' -Arguments ($Where + @{ TaskScript = (Get-UpdateTaskScript) })
    $Idle = 0
    while ($true) {
        Start-Sleep -Seconds 20
        $null = Get-UpdateSecondsLeft -Connection $Connection
        $State = Invoke-UpdateGuest -Connection $Connection -Name 'Read-UpdateGuestRound' -Arguments $Where
        if ($State.Json) { return ($State.Json | ConvertFrom-Json) }
        if ('Running', 'Queued' -contains $State.TaskState) { $Idle = 0; continue }
        $Idle++
        if ($Idle -ge 3) {
            return [pscustomobject]@{ Round = $Round; Found = $null; Updates = @(); RebootRequired = $true; Error = "zadanie zakończone bez wyniku (stan '$($State.TaskState)', ostatnio: $($State.LastLine))" }
        }
    }
}

function Stop-UpdateVm {
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Connection)
    Stop-VM -Name $Connection.VmName -Force -ErrorAction Stop
    while ([string](Get-VM -Name $Connection.VmName -ErrorAction Stop).State -ne 'Off') {
        $null = Get-UpdateSecondsLeft -Connection $Connection
        Start-Sleep -Seconds 5
    }
}

function Invoke-UpdateVmRun {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$VmName,
        [string]$BaseCheckpoint = 'czysta-26H2',
        [Parameter(Mandatory)][AllowEmptyString()][string]$CheckpointName,
        [int]$TimeoutMinutes = 180,
        [int]$MaxRounds = 5
    )
    $VmName = (Get-DsoVmDefinition -VmName $VmName).Name
    Assert-UpdateCheckpointName -CheckpointName $CheckpointName -BaseCheckpoint $BaseCheckpoint
    Assert-DsoVmLiveAllowed
    # Odmowy przed blokiem try: sprzątanie w finally cofa VM, a cudzego przebiegu nie wolno cofnąć.
    Assert-UpdateVmOff -VmName $VmName
    $Existing = @(Get-VMSnapshot -VMName $VmName -ErrorAction Stop | ForEach-Object { [string]$_.Name })
    if ($Existing -notcontains $BaseCheckpoint) { throw "VM '$VmName' nie ma checkpointu bazowego '$BaseCheckpoint'." }
    if ($Existing -contains $CheckpointName) { throw "Checkpoint '$CheckpointName' VM '$VmName' już istnieje; usuń go przez -Remove albo podaj inną nazwę." }
    $Connection = @{
        VmName = $VmName; Credential = (Get-DsoVmCredential -VmName $VmName); Session = $null; Definitions = (Get-UpdateRemoteScript)
        Watch = [System.Diagnostics.Stopwatch]::StartNew(); LimitSeconds = 60 * $TimeoutMinutes
    }
    $Kb = [System.Collections.Generic.List[string]]::new()
    $Summary = $null
    $PrimaryError = $null
    try {
        Restore-VmCleanState -VmName $VmName -CheckpointName $BaseCheckpoint
        Start-VM -Name $VmName -ErrorAction Stop
        Connect-UpdateVm -Connection $Connection
        Connect-VMNetworkAdapter -VMName $VmName -SwitchName 'Default Switch' -ErrorAction Stop
        for ($Round = 1; ; $Round++) {
            $Result = Invoke-UpdateRound -Connection $Connection -Round $Round
            $FoundText = if ($null -eq $Result.Found) { 'nie wiadomo' } else { [string]$Result.Found }
            Write-Host "$(Get-Date -Format 'HH:mm:ss') $VmName runda ${Round}: znalezione $FoundText, restart wymagany: $($Result.RebootRequired)$(if ($Result.Error) { ", błąd: $($Result.Error)" })"
            foreach ($Update in @($Result.Updates)) {
                Write-Host "    $($Update.Title): wynik $($Update.ResultCode) $($Update.HResult)"
                # 2 = zainstalowana, 3 = zainstalowana z ostrzeżeniami.
                if (2, 3 -contains $Update.ResultCode) { foreach ($Id in ([string]$Update.Kb -split ',')) { if ($Id) { $Kb.Add("KB$Id") } } }
            }
            if ($null -ne $Result.Found -and [int]$Result.Found -eq 0 -and -not $Result.RebootRequired -and -not $Result.Error) { break }
            if ($Round -ge $MaxRounds) {
                throw "po $MaxRounds rundach VM nadal nie jest aktualna (znalezione: $FoundText, restart wymagany: $($Result.RebootRequired), błąd: $($Result.Error)): $(@($Result.Updates | ForEach-Object { $_.Title }) -join '; ')"
            }
            Restart-UpdateVm -Connection $Connection
        }
        Disconnect-VMNetworkAdapter -VMName $VmName -ErrorAction Stop
        Connect-UpdateVm -Connection $Connection
        $Summary = Invoke-UpdateGuest -Connection $Connection -Name 'Get-UpdateGuestSummary'
        if ($Summary.RebootRequired) { throw 'Windows po ostatniej rundzie nadal czeka na restart; checkpoint nie powstał.' }
        $null = Invoke-UpdateGuest -Connection $Connection -Name 'Clear-UpdateGuest' -Arguments @{ Directory = 'C:\dso-update' }
        Stop-UpdateVm -Connection $Connection
        Checkpoint-VM -Name $VmName -SnapshotName $CheckpointName -ErrorAction Stop
    }
    catch { $PrimaryError = $_.Exception.Message }
    finally {
        if ($null -ne $Connection.Session) { Remove-PSSession -Session $Connection.Session -ErrorAction SilentlyContinue }
        # Revert, odłączenie karty i kontrola stanu końcowego; błąd sprzątania nigdy nie jest ukrywany.
        $Cleanup = Complete-ExploreVmCleanup -VmName $VmName -CheckpointName $BaseCheckpoint
        if (-not $Cleanup.Ok) { $PrimaryError = (@($PrimaryError, "sprzątanie VM: $(@($Cleanup.Problems) -join ' | ')") | Where-Object { $_ }) -join ' | ' }
    }
    if ($PrimaryError) { throw "VM '$VmName': $PrimaryError" }
    return [pscustomobject]@{
        VmName = $VmName; CheckpointName = $CheckpointName; Build = [string]$Summary.Build
        Kb = @(@($Summary.HotFixes) + $Kb.ToArray() | Where-Object { $_ } | Sort-Object -Unique)
    }
}

function Remove-UpdateCheckpoint {
    # Usuwa jeden checkpoint o dokładnie tej nazwie; podrzędne zostają.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$VmName,
        [string]$BaseCheckpoint = 'czysta-26H2',
        [Parameter(Mandatory)][AllowEmptyString()][string]$CheckpointName
    )
    $VmName = (Get-DsoVmDefinition -VmName $VmName).Name
    Assert-UpdateCheckpointName -CheckpointName $CheckpointName -BaseCheckpoint $BaseCheckpoint
    Assert-DsoVmLiveAllowed
    Assert-UpdateVmOff -VmName $VmName
    if (@(Get-VMSnapshot -VMName $VmName -ErrorAction Stop | ForEach-Object { [string]$_.Name }) -notcontains $CheckpointName) { throw "VM '$VmName' nie ma checkpointu '$CheckpointName'." }
    Remove-VMSnapshot -VMName $VmName -Name $CheckpointName -Confirm:$false -ErrorAction Stop
}

# Przy dot-sourcingu (testy) tylko definicje; przebieg tylko przy zwykłym wywołaniu skryptu.
if ($MyInvocation.InvocationName -ne '.') {
    $ExitCode = 1
    try {
        Set-StrictMode -Version Latest
        $ErrorActionPreference = 'Stop'
        $Principal = New-Object System.Security.Principal.WindowsPrincipal([System.Security.Principal.WindowsIdentity]::GetCurrent())
        if (-not $Principal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)) {
            throw 'Uruchom skrypt w sesji PowerShell jako administrator (Hyper-V i PowerShell Direct tego wymagają).'
        }
        if ($Remove) {
            Remove-UpdateCheckpoint -VmName $VmName -BaseCheckpoint $BaseCheckpoint -CheckpointName $CheckpointName
            Write-Host "VM '$VmName': checkpoint '$CheckpointName' usunięty."
        }
        else {
            $Done = Invoke-UpdateVmRun -VmName $VmName -BaseCheckpoint $BaseCheckpoint -CheckpointName $CheckpointName -TimeoutMinutes $TimeoutMinutes
            Write-Host "VM '$($Done.VmName)': checkpoint '$($Done.CheckpointName)' utworzony."
            Write-Host "Build: $($Done.Build)"
            Write-Host "KB: $(@($Done.Kb) -join ', ')"
        }
        $ExitCode = 0
    }
    catch {
        Write-Host "BŁĄD: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host $_.ScriptStackTrace -ForegroundColor DarkGray
        $ExitCode = 1
    }
    exit $ExitCode
}
