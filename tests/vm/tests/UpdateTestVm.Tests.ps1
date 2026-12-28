BeforeDiscovery {
    $script:HasHyperV = [bool](Get-Module -ListAvailable -Name Hyper-V)
}

BeforeAll {
    # Wyłącznik: żaden test na mockach nie może dotknąć prawdziwego Hyper-V (patrz Support\NoLiveVm.ps1).
    . (Join-Path $PSScriptRoot 'Support\NoLiveVm.ps1')
    Import-Module (Join-Path $PSScriptRoot '..\modules\VmCommon.psm1') -Force
    Import-Module (Join-Path $PSScriptRoot '..\modules\VmHost.psm1') -Force
    $script:UpdateScriptPath = (Resolve-Path (Join-Path $PSScriptRoot '..\Update-TestVm.ps1')).ProviderPath
    # Przy '.' skrypt tylko definiuje funkcje; obowiązkowe parametry podajemy, ale nic ich nie używa.
    . $script:UpdateScriptPath -VmName 'DSO-EN-Pro' -CheckpointName 'test'

    function script:New-FakeUpdate {
        param([string]$Title, [string]$Kb, [bool]$Downloads = $true, [bool]$Eula = $true)
        $Update = [pscustomobject]@{ Title = $Title; KBArticleIDs = @($Kb); EulaAccepted = $Eula; IsDownloaded = $false; Downloads = $Downloads }
        $Update | Add-Member -MemberType ScriptMethod -Name AcceptEula -Value { $this.EulaAccepted = $true }
        return $Update
    }

    function script:New-FakeSession {
        # Atrapa Microsoft.Update.Session: prawdziwy obiekt COM nigdy nie powstaje w testach.
        param([object[]]$Updates = @(), [int]$FailedSearches = 0, [int]$SearchCode = 2)
        $Session = [pscustomobject]@{ Updates = $Updates; FailedSearches = $FailedSearches; SearchCode = $SearchCode; Searches = 0; Criteria = $null; Installed = @() }
        $Session | Add-Member -MemberType ScriptMethod -Name CreateUpdateSearcher -Value {
            $Searcher = [pscustomobject]@{ Owner = $this }
            $Searcher | Add-Member -MemberType ScriptMethod -Name Search -Value {
                param($Criteria)
                $this.Owner.Searches++
                $this.Owner.Criteria = $Criteria
                if ($this.Owner.Searches -le $this.Owner.FailedSearches) { throw 'brak sieci' }
                return [pscustomobject]@{ ResultCode = $this.Owner.SearchCode; Updates = $this.Owner.Updates }
            }
            return $Searcher
        }
        $Session | Add-Member -MemberType ScriptMethod -Name CreateUpdateDownloader -Value {
            $Downloader = [pscustomobject]@{ Updates = $null }
            $Downloader | Add-Member -MemberType ScriptMethod -Name Download -Value {
                foreach ($Item in $this.Updates) { $Item.IsDownloaded = $Item.Downloads }
                return [pscustomobject]@{ ResultCode = 2; HResult = 0 }
            }
            return $Downloader
        }
        $Session | Add-Member -MemberType ScriptMethod -Name CreateUpdateInstaller -Value {
            $Installer = [pscustomobject]@{ Updates = $null; Owner = $this }
            $Installer | Add-Member -MemberType ScriptMethod -Name Install -Value {
                $this.Owner.Installed = @($this.Updates | ForEach-Object { $_.Title })
                $Result = [pscustomobject]@{ ResultCode = 2; HResult = 0; RebootRequired = $true }
                $Result | Add-Member -MemberType ScriptMethod -Name GetUpdateResult -Value { param($Index) [pscustomobject]@{ ResultCode = 2; HResult = 0 } }
                return $Result
            }
            return $Installer
        }
        return $Session
    }

    function script:New-Round {
        param([object]$Found, [bool]$Reboot = $false, [string]$ErrorText, [object[]]$Updates = @())
        return [pscustomobject]@{ Round = 1; Found = $Found; Updates = $Updates; RebootRequired = $Reboot; Error = $(if ($ErrorText) { $ErrorText } else { $null }) }
    }
}

Describe 'Nazwa VM i checkpointu' {
    BeforeEach {
        Mock Assert-DsoVmLiveAllowed { }
        Mock Get-DsoVmCredential { throw 'nie wolno' }
        Mock Restore-VmCleanState { throw 'nie wolno' }
    }
    It 'odmowa dla nazwy spoza Get-DsoVmDefinitions (<Name>)' -ForEach @(@{ Name = 'GEN-1' }, @{ Name = 'DSO-26H2-Pro' }, @{ Name = 'DSO-EN-Pro-x' }, @{ Name = '*' }) {
        { Invoke-UpdateVmRun -VmName $Name -CheckpointName 'aktualna' } | Should -Throw '*Nieznana VM*'
        { Remove-UpdateCheckpoint -VmName $Name -CheckpointName 'aktualna' } | Should -Throw '*Nieznana VM*'
        Should -Invoke Restore-VmCleanState -Times 0 -Exactly
    }
    It 'odmowa dla nazwy checkpointu <Name>: baza, wieloznacznik albo znaki spoza listy' -ForEach @(@{ Name = 'czysta-26H2' }, @{ Name = 'CZYSTA-26h2' }, @{ Name = 'moja-baza' }, @{ Name = '*' }, @{ Name = 'aktualna-?' }, @{ Name = 'a b' }, @{ Name = '' }) {
        { Assert-UpdateCheckpointName -CheckpointName $Name -BaseCheckpoint 'moja-baza' } | Should -Throw '*-CheckpointName*'
        { Invoke-UpdateVmRun -VmName 'DSO-EN-Pro' -BaseCheckpoint 'moja-baza' -CheckpointName $Name } | Should -Throw
        { Remove-UpdateCheckpoint -VmName 'DSO-EN-Pro' -BaseCheckpoint 'moja-baza' -CheckpointName $Name } | Should -Throw
        Should -Invoke Restore-VmCleanState -Times 0 -Exactly
    }
    It 'poprawna nazwa przechodzi' {
        { Assert-UpdateCheckpointName -CheckpointName 'aktualna-2026-12-28' -BaseCheckpoint 'czysta-26H2' } | Should -Not -Throw
    }
}

Describe 'Runda w VM (atrapy Microsoft.Update.Session)' {
    BeforeEach {
        Mock Assert-UpdateInsideVm { }
        Mock Test-UpdateRebootRequired { $true }
        Mock Start-Sleep { }
        $script:Dir = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $script:Dir -Force
        $script:Lists = @{ DownloadList = (New-Object System.Collections.ArrayList); InstallList = (New-Object System.Collections.ArrayList) }
        function script:Read-Round { Get-Content -LiteralPath (Join-Path $script:Dir 'round-1.json') -Raw -Encoding UTF8 | ConvertFrom-Json }
    }
    It 'znalezione poprawki: licencja, pobranie, instalacja tylko pobranych, wynik każdej w pliku' {
        $Updates = @((New-FakeUpdate 'Zbiorcza' '5143579' -Eula $false), (New-FakeUpdate 'Niepobrana' '111' -Downloads $false))
        $Session = New-FakeSession -Updates $Updates
        Invoke-UpdateGuestRound -UpdateSession $Session @script:Lists -Round 1 -Directory $script:Dir
        $R = Read-Round
        $Session.Criteria | Should -BeExactly "IsInstalled=0 and IsHidden=0 and Type='Software'"
        $R.Found | Should -Be 2
        $R.RebootRequired | Should -BeTrue
        $R.Error | Should -BeNullOrEmpty
        $Session.Installed | Should -Be @('Zbiorcza')
        $Updates[0].EulaAccepted | Should -BeTrue
        @($R.Updates | ForEach-Object { "$($_.Kb)|$($_.Downloaded)|$($_.ResultCode)" }) | Should -Be @('5143579|True|2', '111|False|')
    }
    It 'nic do zainstalowania: Found = 0, bez pobierania' {
        $Session = New-FakeSession
        $Session | Add-Member -MemberType ScriptMethod -Name CreateUpdateDownloader -Value { throw 'nie wolno' } -Force
        Mock Test-UpdateRebootRequired { $false }
        Invoke-UpdateGuestRound -UpdateSession $Session @script:Lists -Round 1 -Directory $script:Dir
        $R = Read-Round
        $R.Found | Should -Be 0
        $R.RebootRequired | Should -BeFalse
        $R.Error | Should -BeNullOrEmpty
    }
    It 'sieć jeszcze nie działa: wyszukiwanie ponawiane' {
        $Session = New-FakeSession -FailedSearches 3
        Invoke-UpdateGuestRound -UpdateSession $Session @script:Lists -Round 1 -Directory $script:Dir
        $Session.Searches | Should -Be 4
        (Read-Round).Found | Should -Be 0
    }
    It 'nieudane wyszukiwanie nigdy nie udaje zera: Found puste i Error (<Name>)' -ForEach @(@{ Name = 'wyjątek'; Fails = 99; Code = 2 }, @{ Name = 'kod 4 z pustą listą'; Fails = 0; Code = 4 }) {
        Invoke-UpdateGuestRound -UpdateSession (New-FakeSession -FailedSearches $Fails -SearchCode $Code) @script:Lists -Round 1 -Directory $script:Dir -SearchAttempts 2
        $R = Read-Round
        $R.Found | Should -BeNullOrEmpty
        $R.Error | Should -Not -BeNullOrEmpty
    }
    It 'funkcje w VM odmawiają poza VM, zanim cokolwiek zrobią (<Name>)' -ForEach @(
        @{ Name = 'Invoke-UpdateGuestRound'; Arguments = @{ Round = 1; Directory = 'C:\nie-ma-takiego' } }
        @{ Name = 'Start-UpdateGuestRound'; Arguments = @{ Round = 1; Directory = 'C:\nie-ma-takiego'; TaskScript = 'x' } }
        @{ Name = 'Restart-UpdateGuest'; Arguments = @{} }
        @{ Name = 'Clear-UpdateGuest'; Arguments = @{ Directory = 'C:\nie-ma-takiego' } }
    ) {
        Mock Assert-UpdateInsideVm { throw 'poza VM' }
        Mock Register-ScheduledTask { throw 'nie wolno' }
        Mock Restart-Computer { throw 'nie wolno' }
        Mock Remove-Item { throw 'nie wolno' }
        { & $Name @Arguments } | Should -Throw '*poza VM*'
        Test-Path -LiteralPath 'C:\nie-ma-takiego' | Should -BeFalse
    }
    It 'Assert-UpdateInsideVm: tylko nazwy komputerów z definicji' {
        $Real = (Get-Command Assert-UpdateInsideVm -CommandType Function).ScriptBlock
        { & $Real -ComputerName 'DSO-EN-PRO' } | Should -Throw '*DSO_VM_TESTS_MOCK_ONLY*'
        $Saved = $env:DSO_VM_TESTS_MOCK_ONLY
        try {
            [Environment]::SetEnvironmentVariable('DSO_VM_TESTS_MOCK_ONLY', $null)
            { & $Real -ComputerName 'HOST-PC' } | Should -Throw '*tylko w VM*'
            foreach ($Definition in Get-DsoVmDefinitions) { { & $Real -ComputerName $Definition.ComputerName } | Should -Not -Throw }
        }
        finally { $env:DSO_VM_TESTS_MOCK_ONLY = $Saved }
    }
}

Describe 'Skrypt zadania i plik' {
    It 'treść zadania: poprawna składnia, bezpiecznik przed obiektem COM, tylko funkcje, które sama definiuje' {
        $Text = Get-UpdateTaskScript
        $Errors = $null
        $Ast = [System.Management.Automation.Language.Parser]::ParseInput($Text, [ref]$null, [ref]$Errors)
        @($Errors).Count | Should -Be 0
        @($Ast.ParamBlock.Parameters | ForEach-Object { $_.Name.VariablePath.UserPath }) | Should -Be @('Round', 'Directory')
        $Defined = @($Ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true) | ForEach-Object { $_.Name })
        $Called = @($Ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] }, $true) | ForEach-Object { $_.GetCommandName() } | Where-Object { $_ -like '*-Update*' } | Sort-Object -Unique)
        $Called | Should -Contain 'Invoke-UpdateGuestRound'
        foreach ($Name in $Called) { $Defined | Should -Contain $Name }
        $Text.LastIndexOf('Assert-UpdateInsideVm') | Should -BeLessThan $Text.IndexOf('Microsoft.Update.Session')
    }
    It 'BOM UTF-8 w skrypcie i w testach; nagłówek z instrukcją i opisem' {
        foreach ($Path in $script:UpdateScriptPath, (Join-Path $PSScriptRoot 'UpdateTestVm.Tests.ps1')) { ([System.IO.File]::ReadAllBytes($Path)[0..2] -join ',') | Should -Be '239,187,191' -Because $Path }
        $Text = [System.IO.File]::ReadAllText($script:UpdateScriptPath, [System.Text.Encoding]::UTF8)
        $Text | Should -Match 'Instrukcja uruchomienia'
        $Text | Should -Match 'Opis działania'
    }
}

Describe 'Połączenie, restart i odpytywanie rundy' -Skip:(-not $script:HasHyperV) {
    BeforeEach {
        Mock Assert-DsoVmLiveAllowed { }
        Mock Start-Sleep { }
        Mock Remove-PSSession -RemoveParameterValidation 'Session' { }
        $script:Clock = 0
        Mock Get-UpdateElapsedSeconds { $script:Clock }
        $script:Connection = @{ VmName = 'DSO-EN-Pro'; Credential = [pscredential]::new('Administrator', (ConvertTo-SecureString 'x' -AsPlainText -Force)); Session = $null; Watch = $null; LimitSeconds = 1000; Definitions = '' }
    }
    It 'Connect-UpdateVm: zwykły błąd ponawia, błąd uwierzytelnienia przerywa od razu' {
        $script:Tries = 0
        Mock Wait-VmReady { $script:Tries++; if ($script:Tries -lt 3) { throw 'VM jeszcze konfiguruje poprawki' }; $null }
        Connect-UpdateVm -Connection $script:Connection 6>$null
        $script:Tries | Should -Be 3
        Mock Wait-VmReady { $script:Tries++; $E = [System.InvalidOperationException]::new('x'); $E.Data['VmAuthFailure'] = $true; throw $E }
        $script:Tries = 0
        { Connect-UpdateVm -Connection $script:Connection 6>$null } | Should -Throw
        $script:Tries | Should -Be 1
    }
    It 'Connect-UpdateVm: po limicie wyjątek' {
        Mock Wait-VmReady { $script:Clock += 600; throw 'nie wstała' }
        { Connect-UpdateVm -Connection $script:Connection 6>$null } | Should -Throw '*limit*'
    }
    It 'Restart-UpdateVm: stara instancja (ten sam czas startu) nie uchodzi za restart' {
        $Ticks = 638000000000000000
        $script:Boots = [System.Collections.Generic.Queue[long]]::new()
        foreach ($Value in $Ticks, $Ticks, ($Ticks + 10000000L * 90)) { $script:Boots.Enqueue($Value) }
        Mock Invoke-UpdateGuest { if ($Name -eq 'Get-UpdateGuestBootTicks') { return $script:Boots.Dequeue() } }
        Mock Wait-VmHeartbeatDrop { $true }
        Mock Connect-UpdateVm { }
        Restart-UpdateVm -Connection $script:Connection
        Should -Invoke Connect-UpdateVm -Times 2 -Exactly
        Should -Invoke Invoke-UpdateGuest -Times 1 -Exactly -ParameterFilter { $Name -eq 'Restart-UpdateGuest' }
    }
    It 'Invoke-UpdateRound: czeka na plik wyniku' {
        $script:Polls = 0
        Mock Invoke-UpdateGuest {
            if ($Name -ne 'Read-UpdateGuestRound') { return }
            $script:Polls++
            [pscustomobject]@{ Json = $(if ($script:Polls -ge 3) { '{ "Round": 2, "Found": 4 }' } else { $null }); TaskState = 'Running'; LastLine = '' }
        }
        (Invoke-UpdateRound -Connection $script:Connection -Round 2).Found | Should -Be 4
        $script:Polls | Should -Be 3
    }
    It 'Invoke-UpdateRound: zadanie zgasło bez wyniku = Found puste i Error, a nie zero' {
        Mock Invoke-UpdateGuest { if ($Name -eq 'Read-UpdateGuestRound') { [pscustomobject]@{ Json = $null; TaskState = 'Ready'; LastLine = 'install' } } }
        $R = Invoke-UpdateRound -Connection $script:Connection -Round 1
        $R.Found | Should -BeNullOrEmpty
        $R.Error | Should -Match 'bez wyniku'
    }
    It 'Invoke-UpdateRound: limit czasu = wyjątek' {
        Mock Invoke-UpdateGuest { $script:Clock += 600; if ($Name -eq 'Read-UpdateGuestRound') { [pscustomobject]@{ Json = $null; TaskState = 'Running'; LastLine = 'download' } } }
        { Invoke-UpdateRound -Connection $script:Connection -Round 1 } | Should -Throw '*limit*'
    }
}

Describe 'Przebieg na hoście (atrapy Hyper-V)' -Skip:(-not $script:HasHyperV) {
    BeforeEach {
        $script:Calls = [System.Collections.Generic.List[string]]::new()
        $script:Snapshots = @('czysta-26H2', 'audyt-start')
        $script:VmStates = @{ State = 'Off' }
        Mock Assert-DsoVmLiveAllowed { }
        Mock Start-Sleep { }
        Mock Get-DsoVmCredential { [pscredential]::new('Administrator', (ConvertTo-SecureString 'x' -AsPlainText -Force)) }
        Mock Get-VM { [pscustomobject]@{ Name = $Name; State = $script:VmStates.State } }
        Mock Get-VMSnapshot { $script:Snapshots | ForEach-Object { [pscustomobject]@{ Name = $_ } } }
        Mock Restore-VmCleanState { $script:Calls.Add("revert $VmName $CheckpointName") }
        Mock Start-VM { $script:Calls.Add("start $Name"); $script:VmStates.State = 'Running' }
        Mock Stop-VM { $script:Calls.Add("stop $Name"); $script:VmStates.State = 'Off' }
        Mock Connect-VMNetworkAdapter { $script:Calls.Add("sieć $SwitchName") }
        Mock Disconnect-VMNetworkAdapter { $script:Calls.Add('odłączenie') }
        Mock Checkpoint-VM { $script:Calls.Add("checkpoint $Name $SnapshotName") }
        Mock Remove-VMSnapshot { $script:Calls.Add("usunięcie $VMName $Name") }
        Mock Remove-PSSession -RemoveParameterValidation 'Session' { }
        Mock Connect-UpdateVm { $script:Calls.Add('gotowość') }
        Mock Restart-UpdateVm { $script:Calls.Add('restart') }
        $script:Summary = [pscustomobject]@{ Build = '26300.8000'; HotFixes = @('KB5000001'); RebootRequired = $false }
        Mock Invoke-UpdateGuest { $script:Calls.Add("gość $Name"); if ($Name -eq 'Get-UpdateGuestSummary') { $script:Summary } }
        $script:Rounds = [System.Collections.Generic.Queue[object]]::new()
        Mock Invoke-UpdateRound { $script:Calls.Add("runda $Round"); $script:Rounds.Dequeue() }
        # Sprzątanie (Complete-ExploreVmCleanup) działa w module ExploreCommon, więc osobne atrapy w jego zasięgu.
        Mock -ModuleName ExploreCommon Restore-VmCleanState { $script:Calls.Add("sprzątanie: revert $CheckpointName") }
        Mock -ModuleName ExploreCommon Disconnect-VMNetworkAdapter { $script:Calls.Add('sprzątanie: odłączenie') }
        Mock -ModuleName ExploreCommon Get-VM { [pscustomobject]@{ Name = $Name; State = 'Off' } }
        Mock -ModuleName ExploreCommon Get-VMNetworkAdapter { [pscustomobject]@{ SwitchName = $null } }
    }
    It 'revert -> start -> sieć -> rundy z restartem aż do zera -> odłączenie -> gotowość -> VM wyłączona -> checkpoint -> powrót do bazy' {
        $script:Rounds.Enqueue((New-Round 3 $true -Updates @([pscustomobject]@{ Title = 'Zbiorcza'; Kb = '5143579'; ResultCode = 2; HResult = '0x00000000' }, [pscustomobject]@{ Title = 'Nieudana'; Kb = '999'; ResultCode = 4; HResult = '0x80070643' })))
        $script:Rounds.Enqueue((New-Round 0))
        Set-StrictMode -Version Latest   # jak w bloku głównym skryptu
        $R = Invoke-UpdateVmRun -VmName 'dso-en-pro' -CheckpointName 'aktualna' 6>$null
        @($script:Calls) | Should -Be @('revert DSO-EN-Pro czysta-26H2', 'start DSO-EN-Pro', 'gotowość', 'sieć Default Switch', 'runda 1', 'restart', 'runda 2', 'odłączenie', 'gotowość',
            'gość Get-UpdateGuestSummary', 'gość Clear-UpdateGuest', 'stop DSO-EN-Pro', 'checkpoint DSO-EN-Pro aktualna', 'sprzątanie: revert czysta-26H2', 'sprzątanie: odłączenie')
        $R.Build | Should -Be '26300.8000'
        @($R.Kb) | Should -Be @('KB5000001', 'KB5143579')
    }
    It 'zero poprawek, ale RebootRequired: restart i kolejna runda' {
        $script:Rounds.Enqueue((New-Round 0 $true))
        $script:Rounds.Enqueue((New-Round 0))
        $null = Invoke-UpdateVmRun -VmName 'DSO-EN-Pro' -CheckpointName 'aktualna' 6>$null
        @($script:Calls | Where-Object { $_ -eq 'restart' }).Count | Should -Be 1
        $script:Calls | Should -Contain 'checkpoint DSO-EN-Pro aktualna'
    }
    It 'po 5 rundach nadal są poprawki = błąd z tytułami, bez checkpointu, karta odłączona' {
        foreach ($I in 1..6) { $script:Rounds.Enqueue((New-Round 1 -Updates @([pscustomobject]@{ Title = 'Uparta'; Kb = '1'; ResultCode = 4 }))) }
        { Invoke-UpdateVmRun -VmName 'DSO-EN-Pro' -CheckpointName 'aktualna' 6>$null } | Should -Throw '*Uparta*'
        @($script:Calls | Where-Object { $_ -like 'runda *' }).Count | Should -Be 5
        Should -Invoke Checkpoint-VM -Times 0 -Exactly
        @($script:Calls)[-2..-1] | Should -Be @('sprzątanie: revert czysta-26H2', 'sprzątanie: odłączenie')
    }
    It 'RebootRequired w kontroli końcowej = błąd bez checkpointu' {
        $script:Rounds.Enqueue((New-Round 0))
        $script:Summary.RebootRequired = $true
        { Invoke-UpdateVmRun -VmName 'DSO-EN-Pro' -CheckpointName 'aktualna' 6>$null } | Should -Throw '*restart*'
        Should -Invoke Checkpoint-VM -Times 0 -Exactly
    }
    It 'po błędzie zawsze odłączenie karty i powrót do bazy (<Name>)' -ForEach @(
        @{ Name = 'start'; Break = { Mock Start-VM { throw 'padło' } } }
        @{ Name = 'sieć'; Break = { Mock Connect-VMNetworkAdapter { throw 'padło' } } }
        @{ Name = 'runda'; Break = { Mock Invoke-UpdateRound { throw 'padło' } } }
        @{ Name = 'odłączenie przed checkpointem'; Break = { $script:Rounds.Enqueue((New-Round 0)); Mock Disconnect-VMNetworkAdapter { throw 'padło' } } }
        @{ Name = 'checkpoint'; Break = { $script:Rounds.Enqueue((New-Round 0)); Mock Checkpoint-VM { throw 'padło' } } }
    ) {
        . $Break
        { Invoke-UpdateVmRun -VmName 'DSO-EN-Pro' -CheckpointName 'aktualna' 6>$null } | Should -Throw '*padło*'
        @($script:Calls)[-2..-1] | Should -Be @('sprzątanie: revert czysta-26H2', 'sprzątanie: odłączenie')
        @($script:Calls | Where-Object { $_ -like 'checkpoint *' }).Count | Should -Be 0
    }
    It 'odmowa bez ruszania VM (także bez revertu w sprzątaniu): <Name>' -ForEach @(
        @{ Name = 'VM pracuje'; Break = { $script:VmStates.State = 'Running' }; Text = '*Running*' }
        @{ Name = 'checkpoint już istnieje'; Break = { $script:Snapshots += 'Aktualna' }; Text = '*już istnieje*' }
        @{ Name = 'brak bazy'; Break = { $script:Snapshots = @('inna') }; Text = '*czysta-26H2*' }
    ) {
        . $Break
        { Invoke-UpdateVmRun -VmName 'DSO-EN-Pro' -CheckpointName 'aktualna' 6>$null } | Should -Throw $Text
        $script:Calls.Count | Should -Be 0
    }
    It '-Remove: Remove-VMSnapshot tylko dla podanej nazwy, bez podrzędnych; czysta-26H2 nigdy' {
        Remove-UpdateCheckpoint -VmName 'DSO-EN-Pro' -CheckpointName 'audyt-start'
        @($script:Calls) | Should -Be @('usunięcie DSO-EN-Pro audyt-start')
        Should -Invoke Remove-VMSnapshot -Times 1 -Exactly -ParameterFilter { $Name -eq 'audyt-start' -and -not $IncludeAllChildSnapshots }
        { Remove-UpdateCheckpoint -VmName 'DSO-EN-Pro' -CheckpointName 'czysta-26H2' -BaseCheckpoint 'inna' } | Should -Throw
        { Remove-UpdateCheckpoint -VmName 'DSO-EN-Pro' -CheckpointName 'nie-ma' } | Should -Throw '*nie ma*'
        $script:VmStates.State = 'Running'
        { Remove-UpdateCheckpoint -VmName 'DSO-EN-Pro' -CheckpointName 'audyt-start' } | Should -Throw '*Running*'
        Should -Invoke Remove-VMSnapshot -Times 1 -Exactly
    }
}

AfterAll { Clear-NoLiveVm }
