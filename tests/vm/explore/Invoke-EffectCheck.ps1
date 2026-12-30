<#
Instrukcja uruchomienia:
    Windows PowerShell 5.1 uruchomiony jako administrator, na hoście z Hyper-V. VM wyłączona, z checkpointem -CheckpointName i 'czysta-26H2'.
    Jedna VM na proces; najwyżej dwie VM naraz. Build zawsze z kopii poza repo (zwykły katalog albo rozpakowany zip z podkatalogiem DSOptimizer).
        .\tests\vm\explore\Invoke-EffectCheck.ps1 -VmName DSO-EN-Pro -CheckpointName aktualna-2026-12-28 -BuildDirectory C:\kopie\app-nowy `
            -PreviousBuildDirectory C:\kopie\app-408 -OutDirectory C:\wyniki\skutek
    -Item <element>[,<element>…]: wybrane elementy (bez -Item wszystkie dostępne na tej edycji). -ShowPlan: sam plan jako JSON, nic nie uruchamia.
    -PreviousBuildDirectory jest potrzebny tylko dla classic-menu-upgrade. -OutDirectory musi być nowy: gotowego effect.json skrypt nie nadpisuje.
    Czas: ok. 5-10 minut na element; netfx35 do godziny.
Opis działania:
    Sprawdza, co widać na ekranie po zmianie, a nie tylko wartość w rejestrze. Program potrafił zgłaszać „zastosowane”, choć menu się nie zmieniało.
    Każdy element startuje od -CheckpointName i kończy się (finally) revertem do 'czysta-26H2', odłączeniem karty i kontrolą, że VM jest wyłączona.
    Program (CLI) i sondy działają w sesji zalogowanego 'dso' z podniesionym tokenem, z zadania Harmonogramu, jak po zgodzie UAC. Sondy okien
    pochodzą z Invoke-E4A1Exploration.ps1. Tekst ze zrzutów (nagłówki menu Start, wersja menu) czyta na hoście rozpoznawanie tekstu Windows.
    Elementy:
      classic-menu            menu pulpitu i pliku: Windows 11 -> klasyczne (okno klasy #32768) -> Windows 11
      classic-menu-upgrade    zmiana z poprzedniego wydania: Partial, cofnięcie; ponowne zastosowanie, klasyczne menu, cofnięcie bez resztek
      classic-menu-nojournal  cofnięcie bez zapisanej historii (tylko zapis)
      start-section           sekcja „Proponowane”/„Ostatnie”: jest -> znika -> wraca; najpierw powstaje jej treść (skróty i otwarte pliki)
      end-task, widgets       „Zakończ zadanie” w menu na pasku; przycisk widżetów
      search-web, start-tips, menu-delay   po którym kroku widać skutek (tylko zapis)
      file-extensions, hidden-files, this-pc, taskbar-left, task-view, taskbar-search
                              przełączniki Eksploratora i paska: skutek zaraz po zmianie, po restarcie Eksploratora, po ponownym zalogowaniu i po
                              cofnięciu. Kiedy ma być widoczny, mówi pole effectAfter w ux.json. Chronione pliki systemowe nigdy się nie pokazują.
                              Zrzuty pulpitu (*-desktop.png) przy file-extensions i hidden-files ocenia człowiek. Ok. 10 minut na element.
      session (Pro)           program w sesji odłączonej od konsoli zna użytkownika i nie odmawia
      two-accounts            program uruchomiony drugim kontem w sesji 'dso': użytkownik pewny i odmowa instalacji; gdy w tej sesji działa też
                              explorer.exe drugiego konta – użytkownik niepewny i odmowa. Ten explorer.exe to proces zastępczy o tej nazwie, bo
                              nie sprawdzono, czy prawdziwy Eksplorator drugiego konta zostaje w cudzej sesji.
      rustdesk, netfx35       prawdziwa instalacja z siecią i drugie uruchomienie bez powtarzania pracy
    Wynik elementu: Pass; Fail (także brak dowolnej obserwacji); Recorded (tylko zapis, ocenia człowiek); NotMeasured (przed zmianą nie było tego, co ma
    zniknąć). Przy klasycznym menu pole Scope mówi, które menu Windows 11 było na VM: Microsoft włącza nowe stopniowo, więc przebieg na starym
    menu nie jest dowodem dla nowego.
    Zapis: <OutDirectory>\<VM>\effect.json (po każdym elemencie), shots\<element>\*.png, cli\<element>-<krok>.json.
    Kod wyjścia: 0 = każdy element Pass; 2 = bez Fail, ale są Recorded albo NotMeasured; 1 = Fail albo błąd.
#>
[CmdletBinding()]
param(
    [ValidateSet('DSO-EN-Home', 'DSO-EN-Pro', 'DSO-PL-Pro', 'DSO-PL-Home')][string]$VmName,
    [string]$CheckpointName,
    [string]$BuildDirectory,
    [string]$OutDirectory,
    [string]$PreviousBuildDirectory,
    [string[]]$Item = @(),
    [ValidateRange(60, 7200)][int]$ReadyTimeoutSeconds = 1200,
    [switch]$ShowPlan
)

Import-Module (Join-Path $PSScriptRoot 'ExploreCommon.psm1') -Force
Import-Module (Join-Path (Split-Path -Parent $PSScriptRoot) 'modules\VmCommon.psm1')
Import-Module (Join-Path (Split-Path -Parent $PSScriptRoot) 'modules\VmHost.psm1')
Import-Module (Join-Path (Split-Path -Parent $PSScriptRoot) 'modules\VmRun.psm1')
Import-Module (Join-Path (Split-Path -Parent $PSScriptRoot) 'modules\VmSmoke.psm1')

function Get-EffectE4A1Definition {
    # Definicje sond z Invoke-E4A1Exploration.ps1. Dot-sourcing WEWNĄTRZ funkcji: tamten skrypt ma własne $VmName, $CheckpointName i $OutDirectory,
    # które w zasięgu tego skryptu po cichu podmieniłyby wybraną VM.
    [CmdletBinding()]
    [OutputType([hashtable])]
    param()
    . (Join-Path $PSScriptRoot 'Invoke-E4A1Exploration.ps1')
    $Definitions = @{}
    foreach ($Name in @(Get-E4A1ChildFunctionNames) + @('Get-E4A1ShellProcess')) { $Definitions[$Name] = (Get-Command -Name $Name -CommandType Function -ErrorAction Stop).Definition }
    return $Definitions
}
$script:EffectE4A1Definitions = Get-EffectE4A1Definition

# ---------------------------------------------------------------------------------------------------------------------
# Elementy, plan i reguły (dane).
# ---------------------------------------------------------------------------------------------------------------------

function Get-EffectItemInfo {
    # Mode: Check = ocena, Record = tylko zapis. Precondition = pole, które przed zmianą musi mieć wartość Present, inaczej NotMeasured.
    [CmdletBinding()]
    param()
    $Rows = @(
        @{ Name = 'classic-menu' }
        @{ Name = 'classic-menu-upgrade'; NeedsPrevious = $true }
        @{ Name = 'classic-menu-nojournal'; Mode = 'Record' }
        @{ Name = 'start-section'; Precondition = 'StartSection' }
        @{ Name = 'end-task' }
        @{ Name = 'widgets'; Precondition = 'Widgets' }
        @{ Name = 'search-web'; Mode = 'Record' }
        @{ Name = 'start-tips'; Mode = 'Record' }
        @{ Name = 'menu-delay'; Mode = 'Record' }
        @{ Name = 'file-extensions' }
        @{ Name = 'hidden-files' }
        @{ Name = 'this-pc' }
        @{ Name = 'taskbar-left' }
        @{ Name = 'task-view'; Precondition = 'TaskView' }
        @{ Name = 'taskbar-search'; Precondition = 'SearchBox' }
        @{ Name = 'session'; ProOnly = $true }
        @{ Name = 'two-accounts' }
        @{ Name = 'rustdesk' }
        @{ Name = 'netfx35' }
    )
    foreach ($Row in $Rows) {
        [pscustomobject]@{ Name = $Row.Name; Mode = $(if ($Row.ContainsKey('Mode')) { $Row.Mode } else { 'Check' }); ProOnly = $Row.ContainsKey('ProOnly')
            NeedsPrevious = $Row.ContainsKey('NeedsPrevious'); Precondition = $(if ($Row.ContainsKey('Precondition')) { $Row.Precondition } else { $null }) }
    }
}

function Get-EffectSwitch {
    # Przełączniki Eksploratora i paska: pozycja katalogu, operacje sondy, pola oceniane (przed zmianą, po niej) i pola tylko do zapisu.
    # AppearRetry: brak przycisku przed zmianą i po cofnięciu sprawdzamy ponownie, bo pasek rysuje się z opóźnieniem.
    [CmdletBinding()]
    [OutputType([hashtable])]
    param([Parameter(Mandatory)][string]$Item)
    $Folder = @(@{ Op = 'Folder' }, @{ Op = 'Desktop' })
    switch ($Item) {
        'file-extensions' { return @{ Id = 'ux.file-extensions'; Ops = $Folder; Fields = [ordered]@{ Extensions = @('Hidden', 'Shown'); SystemFiles = @('Hidden', 'Hidden') }; Recorded = @('DesktopShot'); AppearRetry = @() } }
        'hidden-files' { return @{ Id = 'ux.hidden-files'; Ops = $Folder; Fields = [ordered]@{ HiddenFiles = @('Hidden', 'Shown'); SystemFiles = @('Hidden', 'Hidden') }; Recorded = @('DesktopShot'); AppearRetry = @() } }
        'this-pc' { return @{ Id = 'ux.explorer-this-pc'; Ops = @(@{ Op = 'ExplorerStart' }); Fields = [ordered]@{ StartWinE = @('Home', 'ThisPC'); StartIcon = @('Home', 'ThisPC') }; Recorded = @('StartTab'); AppearRetry = @() } }
        'taskbar-left' { return @{ Id = 'ux.taskbar-left'; Ops = @(@{ Op = 'TaskbarIcon'; Field = 'StartSide' }); Fields = [ordered]@{ StartSide = @('Center', 'Left') }; Recorded = @(); AppearRetry = @() } }
        'task-view' { return @{ Id = 'ux.taskbar-task-view'; Ops = @(@{ Op = 'TaskbarIcon'; Field = 'TaskView' }); Fields = [ordered]@{ TaskView = @('Present', 'Absent') }; Recorded = @(); AppearRetry = @('Absent') } }
        'taskbar-search' { return @{ Id = 'ux.taskbar-search'; Ops = @(@{ Op = 'TaskbarIcon'; Field = 'SearchBox' }); Fields = [ordered]@{ SearchBox = @('Present', 'Absent') }; Recorded = @(); AppearRetry = @('Absent') } }
        default { throw "Nieznany przełącznik '$Item'." }
    }
}

function Get-EffectTiming {
    # Kiedy katalog obiecuje skutek pozycji: Now (brak pola effectAfter), explorerRestart albo signIn. Reguły biorą to z katalogu, nie z drugiej listy.
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)][string]$Id)
    $Path = Join-Path (Get-DsoRepoRoot) 'src\DSOptimizer.Catalog\catalog\ux.json'
    $Entry = @([System.IO.File]::ReadAllText($Path, [System.Text.Encoding]::UTF8) | ConvertFrom-Json | ForEach-Object { $_ } | Where-Object { $_.id -eq $Id })
    if ($Entry.Count -ne 1) { throw "Pozycji '$Id' nie ma w ux.json." }
    $Value = [string](Get-EffectProperty -InputObject $Entry[0] -Name 'effectAfter')
    if ($Value) { return $Value }
    return 'Now'
}

function Get-EffectSwitchPlan {
    # Skutek zaraz po zmianie, po restarcie Eksploratora, po ponownym zalogowaniu i po cofnięciu. Ostatnia sonda jest po tym odświeżeniu, które obiecuje katalog.
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Item, [Parameter(Mandatory)][ValidateSet('Now', 'explorerRestart', 'signIn')][string]$Timing)
    $Switch = Get-EffectSwitch -Item $Item
    $Ops = $Switch.Ops
    $RestartExplorer = @{ Do = 'cli'; Command = 'execute'; Id = 'tools.restart-explorer' }
    @{ Key = 'before'; Do = 'probe'; Ops = $Ops; RetryOn = $Switch.AppearRetry }
    @{ Key = 'apply'; Do = 'cli'; Command = 'apply'; Id = $Switch.Id }
    @{ Key = 'after-apply'; Do = 'probe'; Ops = $Ops }
    @{ Key = 'restart' } + $RestartExplorer
    @{ Key = 'after-restart'; Do = 'probe'; Ops = $Ops }
    @{ Key = 'relogon'; Do = 'relogon' }
    @{ Key = 'after-relogon'; Do = 'probe'; Ops = $Ops }
    @{ Key = 'undo'; Do = 'cli'; Command = 'undo'; Id = $Switch.Id }
    @{ Key = 'undone-now'; Do = 'probe'; Ops = $Ops }
    if ($Timing -eq 'signIn') { @{ Key = 'refresh-undo'; Do = 'relogon' } } else { @{ Key = 'refresh-undo' } + $RestartExplorer }
    @{ Key = 'undone'; Do = 'probe'; Ops = $Ops; RetryOn = $Switch.AppearRetry }
}

function Get-EffectSwitchRules {
    # Skutek nie może przyjść później, niż obiecuje katalog, i musi zostać po zalogowaniu. Wcześniejszy tylko zapisujemy ('<any>').
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Item, [Parameter(Mandatory)][ValidateSet('Now', 'explorerRestart', 'signIn')][string]$Timing)
    $Switch = Get-EffectSwitch -Item $Item
    $Any = @('<any>')
    $Rules = [ordered]@{ 'apply.Outcome' = @('Applied'); 'restart.Outcome' = @('Executed'); 'relogon.NewSessionId' = $Any; 'undo.Outcome' = @('Undone') }
    if ($Timing -eq 'signIn') { $Rules['refresh-undo.NewSessionId'] = $Any } else { $Rules['refresh-undo.Outcome'] = @('Executed') }
    foreach ($Field in $Switch.Fields.Keys) {
        $Off = @($Switch.Fields[$Field][0]); $On = @($Switch.Fields[$Field][1])
        $Rules["before.$Field"] = $Off
        $Rules["after-apply.$Field"] = $(if ($Timing -eq 'Now') { $On } else { $Any })
        $Rules["after-restart.$Field"] = $(if ($Timing -eq 'signIn') { $Any } else { $On })
        $Rules["after-relogon.$Field"] = $On
        $Rules["undone-now.$Field"] = $(if ($Timing -eq 'Now') { $Off } else { $Any })
        $Rules["undone.$Field"] = $Off
    }
    foreach ($Field in $Switch.Recorded) { foreach ($Step in 'before', 'after-apply', 'after-restart', 'after-relogon', 'undone-now', 'undone') { $Rules["$Step.$Field"] = $Any } }
    return $Rules
}

function Get-EffectPlan {
    # Kroki elementu po kolei. Do: build | probe | cli | othercli | menukeys | removejournal | relogon | disconnect | network | service | netfx35 | dismenable | dismunknown.
    # RetryOn: stany, po których sonda pyta jeszcze raz (Unknown zawsze); Absent tylko tam, gdzie element ma się dopiero pojawić.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Item,
        [Parameter(Mandatory)][ValidateSet('pl', 'en')][string]$Language
    )
    $Menu = 'ux.classic-context-menu'
    $BothMenus = @(@{ Op = 'ContextMenu' }, @{ Op = 'FileMenu' })
    $BuildNew = @{ Key = 'build'; Do = 'build'; Build = 'new' }
    $BuildPrevious = @{ Key = 'build'; Do = 'build'; Build = 'previous' }
    $Restart = @{ Key = 'restart'; Do = 'cli'; Command = 'execute'; Id = 'tools.restart-explorer' }
    $Network = @{ Key = 'network'; Do = 'network' }

    $Toggle = {
        # Zmiana i cofnięcie, sonda zawsze po restarcie Eksploratora.
        param([string]$Id, [object[]]$Ops, [string[]]$AppearRetry)
        $Attempts = if ($AppearRetry.Count -gt 0) { 8 } else { 4 }
        @{ Key = 'before'; Do = 'probe'; Ops = $Ops; RetryOn = $AppearRetry; MaxAttempts = $Attempts }
        @{ Key = 'apply'; Do = 'cli'; Command = 'apply'; Id = $Id }
        @{ Key = 'restart'; Do = 'cli'; Command = 'execute'; Id = 'tools.restart-explorer' }
        @{ Key = 'after'; Do = 'probe'; Ops = $Ops }
        @{ Key = 'undo'; Do = 'cli'; Command = 'undo'; Id = $Id }
        @{ Key = 'restart-undo'; Do = 'cli'; Command = 'execute'; Id = 'tools.restart-explorer' }
        @{ Key = 'undone'; Do = 'probe'; Ops = $Ops; RetryOn = $AppearRetry; MaxAttempts = $Attempts }
    }
    $Timeline = {
        # Po którym kroku widać skutek.
        param([string]$Id, [object[]]$Ops)
        @{ Key = 'before'; Do = 'probe'; Ops = $Ops }
        @{ Key = 'apply'; Do = 'cli'; Command = 'apply'; Id = $Id }
        @{ Key = 'after-apply'; Do = 'probe'; Ops = $Ops }
        @{ Key = 'restart'; Do = 'cli'; Command = 'execute'; Id = 'tools.restart-explorer' }
        @{ Key = 'after-restart'; Do = 'probe'; Ops = $Ops }
        @{ Key = 'relogon'; Do = 'relogon' }
        @{ Key = 'after-relogon'; Do = 'probe'; Ops = $Ops }
    }
    switch ($Item) {
        'classic-menu' { $BuildNew; & $Toggle $Menu $BothMenus @() }
        'classic-menu-upgrade' {
            $BuildPrevious
            @{ Key = 'before'; Do = 'probe'; Ops = @(@{ Op = 'ContextMenu' }) }
            @{ Key = 'a-apply'; Do = 'cli'; Command = 'apply'; Id = $Menu }
            $BuildNew
            @{ Key = 'a-detect'; Do = 'cli'; Command = 'detect'; Id = $Menu }
            @{ Key = 'a-undo'; Do = 'cli'; Command = 'undo'; Id = $Menu }
            @{ Key = 'a-keys'; Do = 'menukeys' }
            $BuildPrevious
            @{ Key = 'b-apply'; Do = 'cli'; Command = 'apply'; Id = $Menu }
            $BuildNew
            @{ Key = 'b-reapply'; Do = 'cli'; Command = 'apply'; Id = $Menu }
            $Restart
            @{ Key = 'after'; Do = 'probe'; Ops = $BothMenus }
            @{ Key = 'b-undo'; Do = 'cli'; Command = 'undo'; Id = $Menu }
            @{ Key = 'b-keys'; Do = 'menukeys' }
        }
        'classic-menu-nojournal' {
            $BuildNew
            @{ Key = 'before'; Do = 'probe'; Ops = @(@{ Op = 'ContextMenu' }) }
            @{ Key = 'apply'; Do = 'cli'; Command = 'apply'; Id = $Menu }
            @{ Key = 'journal'; Do = 'removejournal' }
            @{ Key = 'undo'; Do = 'cli'; Command = 'undo'; Id = $Menu }
            @{ Key = 'keys'; Do = 'menukeys' }
            $Restart
            @{ Key = 'after'; Do = 'probe'; Ops = $BothMenus }
        }
        'start-section' {
            $BuildNew
            @{ Key = 'content'; Do = 'probe'; Ops = @(@{ Op = 'StartContent' }); MaxAttempts = 2 }
            & $Toggle 'privacy.start-recommended-section' @(@{ Op = 'Start' }) @('Absent')
        }
        'end-task' { $BuildNew; & $Toggle 'ux.taskbar-end-task' @(@{ Op = 'TaskbarMenu' }) @() }
        'widgets' { $BuildNew; & $Toggle 'privacy.widgets' @(@{ Op = 'Taskbar' }) @('Absent') }
        # Wyniki z internetu i propozycje w Start pojawiają się tylko z siecią.
        'search-web' { $BuildNew; $Network; & $Timeline 'privacy.search-web-results' @(@{ Op = 'Search'; Query = $(if ($Language -eq 'pl') { 'pogoda' } else { 'weather' }) }) }
        'start-tips' { $BuildNew; $Network; & $Timeline 'privacy.start-recommendations' @(@{ Op = 'Start' }) }
        'menu-delay' { $BuildNew; & $Timeline 'ux.menu-delay' @(@{ Op = 'MenuDelay' }) }
        { $_ -in 'file-extensions', 'hidden-files', 'this-pc', 'taskbar-left', 'task-view', 'taskbar-search' } { $BuildNew; Get-EffectSwitchPlan -Item $Item -Timing (Get-EffectTiming -Id (Get-EffectSwitch -Item $Item).Id) }
        'session' {
            $BuildNew
            @{ Key = 'disconnect'; Do = 'disconnect' }
            @{ Key = 'install'; Do = 'cli'; Command = 'list-install' }
            @{ Key = 'apps'; Do = 'cli'; Command = 'list-apps' }
            @{ Key = 'autostart'; Do = 'cli'; Command = 'list-autostart' }
        }
        'two-accounts' {
            $BuildNew
            @{ Key = 'alone-list'; Do = 'othercli'; Command = 'list-install' }
            @{ Key = 'alone-install'; Do = 'othercli'; Command = 'install-apps'; Id = 'install.7zip' }
            @{ Key = 'explorer'; Do = 'probe'; Ops = @(@{ Op = 'OtherExplorer' }); MaxAttempts = 1 }
            @{ Key = 'both-list'; Do = 'othercli'; Command = 'list-install' }
            @{ Key = 'both-install'; Do = 'othercli'; Command = 'install-apps'; Id = 'install.7zip' }
        }
        'rustdesk' {
            $BuildNew; $Network
            @{ Key = 'first'; Do = 'cli'; Command = 'install-apps'; Id = 'install.rustdesk'; TimeoutSeconds = 2400 }
            @{ Key = 'service'; Do = 'service'; Name = 'RustDesk' }
            @{ Key = 'second'; Do = 'cli'; Command = 'install-apps'; Id = 'install.rustdesk'; TimeoutSeconds = 2400 }
        }
        'netfx35' {
            $BuildNew; $Network
            @{ Key = 'first'; Do = 'cli'; Command = 'execute'; Id = 'tools.netfx35'; TimeoutSeconds = 3600 }
            @{ Key = 'value'; Do = 'netfx35' }
            @{ Key = 'first-enable'; Do = 'dismenable' }
            @{ Key = 'second'; Do = 'cli'; Command = 'execute'; Id = 'tools.netfx35'; TimeoutSeconds = 3600 }
            @{ Key = 'second-enable'; Do = 'dismenable' }
            @{ Key = 'unknown'; Do = 'dismunknown' }
        }
        default { throw "Nieznany element '$Item'." }
    }
}

function Get-EffectRules {
    # '<krok>.<pole>' -> dozwolone wartości; '<any>' = dowolna odczytana. Brak wartości i 'Unknown' nigdy nie przechodzą.
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Item)
    $Any = @('<any>')
    $Rules = [ordered]@{}
    $Toggle = {
        param([string[]]$Fields, [string]$Off, [string]$On)
        foreach ($Field in $Fields) { $Rules["before.$Field"] = @($Off) }
        $Rules['apply.Outcome'] = @('Applied')
        $Rules['restart.Outcome'] = @('Executed')
        foreach ($Field in $Fields) { $Rules["after.$Field"] = @($On) }
        $Rules['undo.Outcome'] = @('Undone')
        $Rules['restart-undo.Outcome'] = @('Executed')
        foreach ($Field in $Fields) { $Rules["undone.$Field"] = @($Off) }
    }
    $Timeline = {
        param([string]$Field)
        $Rules["before.$Field"] = $Any
        $Rules['apply.Outcome'] = @('Applied')
        $Rules["after-apply.$Field"] = $Any
        $Rules['restart.Outcome'] = @('Executed')
        $Rules["after-restart.$Field"] = $Any
        $Rules['relogon.NewSessionId'] = $Any
        $Rules["after-relogon.$Field"] = $Any
    }
    switch ($Item) {
        'classic-menu' { & $Toggle @('DesktopMenu', 'FileMenu') 'Modern' 'Classic' }
        'classic-menu-upgrade' {
            $Rules['before.DesktopMenu'] = @('Modern')
            $Rules['a-apply.Outcome'] = @('Applied'); $Rules['a-detect.State'] = @('Partial'); $Rules['a-undo.Outcome'] = @('Undone')
            $Rules['a-keys.OldKey'] = @('Absent'); $Rules['a-keys.NewKey'] = @('Absent')
            $Rules['b-apply.Outcome'] = @('Applied'); $Rules['b-reapply.Outcome'] = @('Applied'); $Rules['restart.Outcome'] = @('Executed')
            $Rules['after.DesktopMenu'] = @('Classic'); $Rules['after.FileMenu'] = @('Classic'); $Rules['b-undo.Outcome'] = @('Undone')
            $Rules['b-keys.OldKey'] = @('Absent'); $Rules['b-keys.NewKey'] = @('Absent')
        }
        'classic-menu-nojournal' {
            $Rules['before.DesktopMenu'] = @('Modern'); $Rules['apply.Outcome'] = @('Applied'); $Rules['journal.Removed'] = @('True'); $Rules['undo.Outcome'] = $Any
            $Rules['keys.OldKey'] = $Any; $Rules['keys.NewKey'] = $Any; $Rules['restart.Outcome'] = @('Executed')
            $Rules['after.DesktopMenu'] = $Any; $Rules['after.FileMenu'] = $Any
        }
        'start-section' { $Rules['content.StartContent'] = @('Created'); & $Toggle @('StartSection') 'Present' 'Absent' }
        'end-task' { & $Toggle @('EndTask') 'Absent' 'Present' }
        'widgets' { & $Toggle @('Widgets') 'Present' 'Absent' }
        'search-web' { $Rules['network.Connected'] = @('True'); & $Timeline 'Search' }
        'start-tips' { $Rules['network.Connected'] = @('True'); & $Timeline 'StartSection' }
        'menu-delay' { & $Timeline 'MenuDelay' }
        { $_ -in 'file-extensions', 'hidden-files', 'this-pc', 'taskbar-left', 'task-view', 'taskbar-search' } { $Rules = Get-EffectSwitchRules -Item $Item -Timing (Get-EffectTiming -Id (Get-EffectSwitch -Item $Item).Id) }
        'session' {
            $Rules['disconnect.Disconnected'] = @('True')
            foreach ($Step in 'install', 'apps', 'autostart') { $Rules["$Step.UserIsCertain"] = @('True'); $Rules["$Step.UserMatches"] = @('True') }
            $Rules['install.WingetState'] = @('Ready'); $Rules['apps.HasApps'] = @('True'); $Rules['apps.UncertainApps'] = @('0'); $Rules['autostart.CanToggle'] = @('True')
        }
        'two-accounts' {
            foreach ($Step in 'alone-list', 'alone-install') { $Rules["$Step.UserMatches"] = @('True'); $Rules["$Step.UserIsCertain"] = @('True'); $Rules["$Step.WingetState"] = @('OtherAccount') }
            $Rules['alone-install.ItemOutcome'] = @('Refused')
            $Rules['explorer.OtherExplorer'] = @('Running')
            foreach ($Step in 'both-list', 'both-install') { $Rules["$Step.UserIsCertain"] = @('False'); $Rules["$Step.WingetState"] = @('UserUncertain') }
            $Rules['both-install.ItemOutcome'] = @('Refused')
        }
        'rustdesk' {
            $Rules['network.Connected'] = @('True'); $Rules['first.ItemOutcome'] = @('Installed'); $Rules['service.Exists'] = @('True'); $Rules['second.ItemOutcome'] = @('AlreadyInstalled')
        }
        'netfx35' {
            $Rules['network.Connected'] = @('True'); $Rules['first.Outcome'] = @('Executed'); $Rules['value.Install'] = @('1'); $Rules['first-enable.Started'] = @('True')
            $Rules['second.Outcome'] = @('Executed'); $Rules['second-enable.Started'] = @('False'); $Rules['unknown.ExitCode'] = $Any
        }
        default { throw "Nieznany element '$Item'." }
    }
    return $Rules
}

function Format-EffectStep {
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)][hashtable]$Step)
    if ($Step.Do -eq 'build') { return "build $($Step.Build)" }
    $Detail = @(foreach ($Name in 'Command', 'Id', 'Name') { if ($Step.ContainsKey($Name)) { $Step[$Name] } })
    if ($Step.Do -eq 'probe') { $Detail = @($Step.Ops | ForEach-Object { $_.Op }) }
    return (@("$($Step.Key):", $Step.Do) + $Detail) -join ' '
}

# ---------------------------------------------------------------------------------------------------------------------
# Werdykt i stany ekranu (czyste funkcje).
# ---------------------------------------------------------------------------------------------------------------------

function Get-EffectProperty {
    # Pole słownika albo obiektu (także po zapisie i odczycie JSON); brak = $null.
    [CmdletBinding()]
    param([AllowNull()]$InputObject, [Parameter(Mandatory)][string]$Name)
    if ($null -eq $InputObject) { return $null }
    if ($InputObject -is [System.Collections.IDictionary]) { if ($InputObject.Contains($Name)) { return $InputObject[$Name] } else { return $null } }
    $Property = $InputObject.PSObject.Properties[$Name]
    if ($null -eq $Property) { return $null }
    return $Property.Value
}

function Get-EffectVerdict {
    # Ocena wyłącznie z zapisanych obserwacji: Pass | Fail | Recorded | NotMeasured, powody i zakres dowodu.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Item,
        [Parameter(Mandatory)][AllowNull()]$Observations
    )
    $Info = @(Get-EffectItemInfo | Where-Object { $_.Name -eq $Item })[0]
    $Before = Get-EffectProperty -InputObject $Observations -Name 'before'
    $Scope = $null
    if ($Item -like 'classic-menu*') {
        $Scope = switch ([string](Get-EffectProperty -InputObject $Before -Name 'MenuVersion')) {
            'New' { 'nowe menu Windows 11' }
            'Old' { 'stare menu Windows 11 (Microsoft włącza nowe stopniowo); ten przebieg nie jest dowodem dla nowego' }
            default { 'nie rozpoznano wersji menu Windows 11 (sprawdź zrzut); ten przebieg nie jest dowodem dla nowego' }
        }
    }
    if ($Info.Precondition -and [string](Get-EffectProperty -InputObject $Before -Name $Info.Precondition) -eq 'Absent') {
        return [pscustomobject]@{ Item = $Item; Verdict = 'NotMeasured'; Reasons = @("nie zmierzono: przed zmianą nie było tego na ekranie (before.$($Info.Precondition) = 'Absent')"); Scope = $Scope }
    }
    $Rules = Get-EffectRules -Item $Item
    $Reasons = @(foreach ($Rule in $Rules.Keys) {
            $StepKey, $Field = $Rule -split '\.', 2
            $Value = [string](Get-EffectProperty -InputObject (Get-EffectProperty -InputObject $Observations -Name $StepKey) -Name $Field)
            if ([string]::IsNullOrWhiteSpace($Value) -or $Value -eq 'Unknown') { "brak obserwacji $Rule"; continue }
            $Allowed = @($Rules[$Rule])
            if ($Allowed -notcontains '<any>' -and $Allowed -notcontains $Value) { "${Rule}: jest '$Value', oczekiwane '$($Allowed -join "' albo '")'" }
        })
    $Verdict = if ($Reasons.Count -gt 0) { 'Fail' } elseif ($Info.Mode -eq 'Record') { 'Recorded' } else { 'Pass' }
    return [pscustomobject]@{ Item = $Item; Verdict = $Verdict; Reasons = $Reasons; Scope = $Scope }
}

function Get-EffectExitCode {
    [CmdletBinding()]
    [OutputType([int])]
    param([Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Results)
    if ($Results.Count -eq 0) { return 1 }
    if (@($Results | Where-Object { @('Pass', 'Recorded', 'NotMeasured') -notcontains $_.Verdict }).Count -gt 0) { return 1 }
    if (@($Results | Where-Object { $_.Verdict -ne 'Pass' }).Count -gt 0) { return 2 }
    return 0
}

function Get-EffectMenuState {
    # Classic | Modern | Unknown z klas nowych okien. Menu pliku liczy się tylko, gdy zaznaczony został ten plik (klik obok otwiera menu pulpitu).
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()]$Result)
    if ($null -eq $Result -or (Get-EffectProperty -InputObject $Result -Name 'Error')) { return 'Unknown' }
    if ($Result.Op -eq 'FileMenu' -and -not (Get-EffectProperty -InputObject $Result -Name 'FileSelected')) { return 'Unknown' }
    if ([bool]$Result.Classic -eq [bool]$Result.Modern) { return 'Unknown' }
    if ($Result.Classic) { return 'Classic' }
    return 'Modern'
}

function Get-EffectMenuVersion {
    # Nowe menu Windows 11 ma „Customize menu” i „App extensions”, stare „Show more options”/„Pokaż więcej opcji”. Polskie nazwy nowego menu to
    # przypuszczenie (nie było go na polskiej VM), więc nierozpoznane = Unknown, nie „stare”.
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()][AllowEmptyCollection()][string[]]$Lines)
    $Text = @($Lines) -join "`n"
    if ($Text -match '(?m)^\W*(Customi.e menu|App extensions|Dostosuj menu|Rozszerzenia aplikacji)') { return 'New' }
    if ($Text -match '(?m)^\W*(Show more options|Poka. wi.cej opcji)') { return 'Old' }
    return 'Unknown'
}

function Get-EffectStartState {
    # Sekcja „Proponowane”/„Ostatnie” z linii tekstu zrzutu. Absent tylko, gdy widać oba sąsiednie nagłówki (przypięte i lista wszystkich) i nic z treści
    # sekcji; zamknięte menu albo nieczytelny zrzut to Unknown. „Ali” to „All” widziane przez rozpoznawanie tekstu z językiem polskim.
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()][AllowEmptyCollection()][string[]]$Lines)
    $Read = @($Lines | Where-Object { $_ } | ForEach-Object { $_.Trim() })
    if (@($Read -match '^(Przypi.te|Pinned)\W*$').Count -eq 0) { return 'Unknown' }
    if (@($Read -match '^(Proponowane|Ostatnie|Recommended|Recent)\W*$').Count -gt 0) { return 'Present' }
    if (@($Read -match 'DSO Skutek|^(Ostatnio dodane|Recently added)\W*$').Count -gt 0) { return 'Unknown' }
    if (@($Read -match '^(Wszystko|All|Ali)\W*$').Count -eq 0) { return 'Unknown' }
    return 'Absent'
}

function Get-EffectWidgetsState {
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()]$Result)
    if ($null -eq $Result -or (Get-EffectProperty -InputObject $Result -Name 'Error')) { return 'Unknown' }
    $Buttons = @($Result.Buttons)
    if (@($Buttons -like 'WidgetsButton |*').Count -gt 0) { return 'Present' }
    if (@($Buttons -like 'StartButton |*').Count -gt 0) { return 'Absent' }
    return 'Unknown'
}

function Get-EffectEndTaskState {
    # Pozycja z drzewa okien albo z tekstu zrzutu; brak liczy się tylko, gdy menu było otwarte („Zamknij okno” jest w nim zawsze).
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()]$Result, [AllowNull()][AllowEmptyCollection()][string[]]$Lines)
    if ($null -eq $Result -or (Get-EffectProperty -InputObject $Result -Name 'Error')) { return 'Unknown' }
    $Read = @(@($Result.MenuItems) + @($Lines) | Where-Object { $_ })
    if (@($Read -match '(Zamknij (wszystkie )?okn|Close (all )?window)').Count -eq 0) { return 'Unknown' }
    if (@($Read -match '(^|\| )\W*(Zako.cz zadanie|End .ask)\W*$').Count -gt 0) { return 'Present' }
    return 'Absent'
}

function Get-EffectFileStates {
    # Trzy pliki sondy (zwykły, ukryty, ukryty systemowy) z nazw widocznych w oknie folderu. Bez zwykłego pliku okno nie jest odczytane: Unknown.
    [CmdletBinding()]
    param([AllowNull()]$Result)
    $States = [ordered]@{ Extensions = 'Unknown'; HiddenFiles = 'Unknown'; SystemFiles = 'Unknown' }
    if ($null -eq $Result -or (Get-EffectProperty -InputObject $Result -Name 'Error')) { return $States }
    $Names = @($Result.Names)
    $Seen = { param([string]$Name) @($Names | Where-Object { $_ -eq $Name -or $_ -eq "$Name.txt" }).Count -gt 0 }
    if (-not (& $Seen 'zwykly')) { return $States }
    $States.Extensions = $(if ($Names -contains 'zwykly.txt') { 'Shown' } else { 'Hidden' })
    $States.HiddenFiles = $(if (& $Seen 'ukryty') { 'Shown' } else { 'Hidden' })
    $States.SystemFiles = $(if (& $Seen 'systemowy') { 'Shown' } else { 'Hidden' })
    return $States
}

function Get-EffectStartFolder {
    # Od czego zaczyna okno albo karta: ThisPC | Home | Mixed | Unknown. Ścieżki powłoki są takie same w każdym języku Windows.
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()][AllowEmptyCollection()][string[]]$Path)
    $Kinds = @($Path | Where-Object { $_ } | ForEach-Object {
            switch ($_) { '::{20D04FE0-3AEA-1069-A2D8-08002B30309D}' { 'ThisPC' } '::{F874310E-B6B7-47DC-BC84-B9E6B38F5903}' { 'Home' } default { 'Other' } }
        } | Select-Object -Unique)
    if ($Kinds.Count -eq 0 -or $Kinds -contains 'Other') { return 'Unknown' }
    if ($Kinds.Count -gt 1) { return 'Mixed' }
    return $Kinds[0]
}

function Get-EffectTaskbarIconState {
    # Jedno pole paska. Bez przycisku Start pasek nie jest odczytany, więc brak innego przycisku nic nie znaczy.
    [CmdletBinding()]
    [OutputType([string])]
    param([AllowNull()]$Result)
    if ($null -eq $Result -or (Get-EffectProperty -InputObject $Result -Name 'Error')) { return 'Unknown' }
    $Buttons = @($Result.Buttons | Where-Object { $_ })
    $Start = @($Buttons | Where-Object { $_.Id -eq 'StartButton' })
    if ($Start.Count -ne 1) { return 'Unknown' }
    switch ([string]$Result.Field) {
        # Wyśrodkowany Start stoi za ikoną widżetów i daleko od krawędzi (223 px na ekranie 1024 px z pięcioma otwartymi programami), po lewej ma 0 px.
        'StartSide' { if (([int]$Start[0].Left - [int]$Result.TrayLeft) -le [int]$Start[0].Width) { return 'Left' } else { return 'Center' } }
        'TaskView' { if (@($Buttons | Where-Object { $_.Id -eq 'TaskViewButton' }).Count -gt 0) { return 'Present' } else { return 'Absent' } }
        'SearchBox' { if (@($Buttons | Where-Object { $_.Id -eq 'SearchButton' }).Count -gt 0) { return 'Present' } else { return 'Absent' } }
        default { return 'Unknown' }
    }
}

function ConvertTo-EffectStates {
    # Wyniki operacji sondy i teksty zrzutów (nazwa pliku -> linie) -> pola obserwacji.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Results,
        [Parameter(Mandatory)][hashtable]$Texts
    )
    $States = [ordered]@{}
    foreach ($Result in $Results) {
        $Shot = [string](Get-EffectProperty -InputObject $Result -Name 'Shot')
        $Lines = @(if ($Shot -and $Texts.ContainsKey($Shot)) { $Texts[$Shot] })
        $Failed = [bool](Get-EffectProperty -InputObject $Result -Name 'Error')
        switch ([string]$Result.Op) {
            { $_ -in 'ContextMenu', 'FileMenu' } {
                $States[$(if ($_ -eq 'ContextMenu') { 'DesktopMenu' } else { 'FileMenu' })] = Get-EffectMenuState -Result $Result
                $Version = Get-EffectMenuVersion -Lines $Lines
                if (-not $States.Contains('MenuVersion') -or $States['MenuVersion'] -eq 'Unknown') { $States['MenuVersion'] = $Version }
            }
            'Start' { $States['StartSection'] = $(if ($Failed) { 'Unknown' } else { Get-EffectStartState -Lines $Lines }) }
            'Taskbar' { $States['Widgets'] = Get-EffectWidgetsState -Result $Result }
            'TaskbarMenu' { $States['EndTask'] = Get-EffectEndTaskState -Result $Result -Lines $Lines }
            'Search' { $States['Search'] = $(if ($Failed -or -not $Shot) { 'Unknown' } else { $Shot }) }
            'MenuDelay' { $States['MenuDelay'] = $(if ($Failed) { 'Unknown' } else { [string]$Result.DelayMs }); $States['SubmenuOpenedMs'] = Get-EffectProperty -InputObject $Result -Name 'OpenedMs' }
            'Folder' { $Files = Get-EffectFileStates -Result $Result; foreach ($Key in $Files.Keys) { $States[$Key] = $Files[$Key] } }
            'Desktop' { $States['DesktopShot'] = $(if ($Failed -or -not $Shot) { 'Unknown' } else { $Shot }) }
            'TaskbarIcon' { $States[[string]$Result.Field] = Get-EffectTaskbarIconState -Result $Result }
            'ExplorerStart' {
                foreach ($Way in @(@('StartWinE', 'WinE'), @('StartTab', 'Tab'), @('StartIcon', 'Icon'))) { $States[$Way[0]] = $(if ($Failed) { 'Unknown' } else { Get-EffectStartFolder -Path @($Result.($Way[1])) }) }
                # Ctrl+T dodaje drugą ścieżkę; jedna to tylko okno z Win+E, więc nowej karty nie odczytano.
                if (@($Result.Tab).Count -lt 2) { $States['StartTab'] = 'Unknown' }
            }
            'StartContent' { $States['StartContent'] = $(if ($Failed) { 'Unknown' } else { 'Created' }) }
            'OtherExplorer' { $States['OtherExplorer'] = $(if ($Failed) { 'Unknown' } else { 'Running' }) }
            default { throw "Nieznana operacja sondy '$($Result.Op)'." }
        }
    }
    return $States
}

function ConvertTo-EffectCliObservation {
    # Raport CLI -> pola do oceny; pola, którego raport nie ma, nie zgadujemy ($null).
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Result, [Parameter(Mandatory)][string]$UserSid)
    $Report = Get-EffectProperty -InputObject $Result -Name 'Report'
    $User = Get-EffectProperty -InputObject $Report -Name 'user'
    $Winget = Get-EffectProperty -InputObject $Report -Name 'winget'
    $InstallItem = Get-EffectProperty -InputObject $Report -Name 'installItems' | Select-Object -First 1
    $Apps = Get-EffectProperty -InputObject $Report -Name 'apps'
    $Autostart = Get-EffectProperty -InputObject $Report -Name 'autostartRows'
    return [pscustomobject][ordered]@{
        ExitCode      = $Result.ExitCode
        TimedOut      = [bool]$Result.TimedOut
        Product       = Get-EffectProperty -InputObject $Report -Name 'product'
        Outcome       = Get-EffectProperty -InputObject $Report -Name 'outcome'
        State         = Get-EffectProperty -InputObject $Report -Name 'state'
        FinalState    = Get-EffectProperty -InputObject $Report -Name 'finalState'
        Message       = Get-EffectProperty -InputObject $Report -Name 'message'
        Warnings      = @(Get-EffectProperty -InputObject $Report -Name 'warnings')
        UserIsCertain = Get-EffectProperty -InputObject $User -Name 'isCertain'
        UserMatches   = $(if ($null -ne $User) { [string](Get-EffectProperty -InputObject $User -Name 'sid') -eq $UserSid } else { $null })
        WingetState   = Get-EffectProperty -InputObject $Winget -Name 'state'
        ItemOutcome   = Get-EffectProperty -InputObject $InstallItem -Name 'outcome'
        ItemMessage   = Get-EffectProperty -InputObject $InstallItem -Name 'message'
        HasApps       = $(if ($null -ne $Apps) { @($Apps).Count -gt 0 } else { $null })
        UncertainApps = $(if ($null -ne $Apps) { @($Apps | Where-Object { $_.removability -eq 'UserUncertain' }).Count } else { $null })
        CanToggle     = $(if ($null -ne $Autostart) { @($Autostart | Where-Object { $_.canToggle }).Count -gt 0 } else { $null })
        ReportError   = Get-EffectProperty -InputObject $Result -Name 'ReportError'
    }
}

# ---------------------------------------------------------------------------------------------------------------------
# Funkcje wysyłane do VM. PowerShell Direct (Administrator): pierwsza grupa. Sesja 'dso' (zadanie Harmonogramu): druga.
# ---------------------------------------------------------------------------------------------------------------------

function Assert-EffectInsideVm {
    # Ostatni bezpiecznik: wylogowanie, klikanie, usuwanie historii i drugie konto tylko w VM DSO, nigdy na hoście ani w testach.
    [CmdletBinding()]
    param([string]$ComputerName = $env:COMPUTERNAME)
    if ($env:DSO_VM_TESTS_MOCK_ONLY) { throw 'Tryb DSO_VM_TESTS_MOCK_ONLY: sprawdzanie skutku nie może działać w testach na mockach.' }
    if (@('DSO-EN-HOME', 'DSO-EN-PRO', 'DSO-PL-PRO', 'DSO-PL-HOME') -notcontains ([string]$ComputerName).ToUpperInvariant()) {
        throw "Sprawdzanie skutku działa tylko w VM DSO (ten komputer: '$ComputerName'); nic nie zostało uruchomione."
    }
}

function Get-EffectMachine {
    [CmdletBinding()]
    param()
    $Meta = Get-ExploreMeta
    return [pscustomobject]@{ UserSid = [string](Get-LocalUser -Name 'dso' -ErrorAction Stop).SID.Value; Build = "$($Meta.CurrentBuild).$($Meta.UBR)"; Edition = $Meta.EditionID; UICulture = $Meta.UICulture }
}

function Get-EffectMenuKeys {
    # Same klucze CLSID, nie tylko InprocServer32: pusty klucz zostawiony po cofnięciu też jest resztką.
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$UserSid)
    $Root = "HKU\$UserSid\Software\Classes"
    if (-not (Read-ExploreRegistryKey -Path $Root).KeyExists) { throw "Nie ma klucza '$Root' (użytkownik wylogowany?); brak kluczy menu nic by nie znaczył." }
    $Out = [ordered]@{}
    foreach ($Entry in @(@('OldKey', '{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}'), @('NewKey', '{51668040-5e31-4023-bbe3-149163bd80f1}'))) {
        $Out[$Entry[0]] = $(if ((Read-ExploreRegistryKey -Path "$Root\CLSID\$($Entry[1])").KeyExists) { 'Present' } else { 'Absent' })
    }
    return [pscustomobject]$Out
}

function Remove-EffectJournal {
    Assert-EffectInsideVm
    $Path = Join-Path $env:ProgramData 'DSOptimizer\journal\journal.json'
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Brak pliku historii '$Path'; nie ma czego usunąć." }
    Remove-Item -LiteralPath $Path -Force -ErrorAction Stop
    return [pscustomobject]@{ Path = $Path; Removed = (-not (Test-Path -LiteralPath $Path)) }
}

function Initialize-EffectSession {
    [CmdletBinding()]
    param()
    if ('DsoEffectSession' -as [type]) { return }
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class DsoEffectSession {
    [DllImport("wtsapi32.dll", SetLastError = true)] public static extern bool WTSLogoffSession(IntPtr server, int sessionId, bool wait);
    [DllImport("kernel32.dll")] public static extern uint WTSGetActiveConsoleSessionId();
}
'@
}

function Invoke-EffectRelogon {
    # Wylogowanie 'dso' i ponowne automatyczne logowanie. WTSLogoffSession, bo Home nie ma logoff.exe; ForceAutoLogon, bo bez niego po zwykłym
    # wylogowaniu zostaje ekran logowania. Dowód: powłoka 'dso' w nowej sesji.
    Assert-EffectInsideVm
    $Old = @(Get-E4A1ShellProcess -UserName 'dso')
    $OldSession = @($Old | ForEach-Object { $_.SessionId } | Select-Object -Unique)
    if ($OldSession.Count -ne 1) { throw "Oczekiwana jedna sesja z powłoką 'dso', jest $($OldSession.Count)." }
    $Winlogon = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon'
    if ([string](Get-ItemProperty -LiteralPath $Winlogon -ErrorAction Stop).AutoAdminLogon -ne '1') { throw 'Automatyczne logowanie jest wyłączone; po wylogowaniu nikt by się nie zalogował.' }
    Set-ItemProperty -LiteralPath $Winlogon -Name 'ForceAutoLogon' -Value '1' -Type String -ErrorAction Stop
    Initialize-EffectSession
    if (-not [DsoEffectSession]::WTSLogoffSession([IntPtr]::Zero, [int]$OldSession[0], $true)) { throw "WTSLogoffSession: błąd $([System.Runtime.InteropServices.Marshal]::GetLastWin32Error())." }
    for ($Poll = 0; $Poll -lt 120; $Poll++) {
        Start-Sleep -Seconds 2
        $New = @(Get-E4A1ShellProcess -UserName 'dso' | Where-Object { $_.SessionId -ne $OldSession[0] })
        if ($New.Count -gt 0) { return [pscustomobject]@{ OldSessionId = [int]$OldSession[0]; NewSessionId = [int]$New[0].SessionId; WaitedSeconds = 2 * ($Poll + 1) } }
    }
    throw "Po wylogowaniu sesji $($OldSession[0]) powłoka 'dso' nie pojawiła się w nowej sesji przez 240 s."
}

function Invoke-EffectDisconnect {
    # Odłącza sesję 'dso' od konsoli (jak przy Pulpicie zdalnym). Bez potwierdzenia, że konsola jest już gdzie indziej, wynik nic by nie znaczył.
    Assert-EffectInsideVm
    $Tool = Join-Path $env:SystemRoot 'System32\tsdiscon.exe'
    if (-not (Test-Path -LiteralPath $Tool)) { throw 'Brak tsdiscon.exe (edycja Home).' }
    Initialize-EffectSession
    $Session = @(Get-E4A1ShellProcess -UserName 'dso' | ForEach-Object { $_.SessionId } | Select-Object -Unique)
    if ($Session.Count -ne 1) { throw "Oczekiwana jedna sesja z powłoką 'dso', jest $($Session.Count)." }
    $ConsoleBefore = [long][DsoEffectSession]::WTSGetActiveConsoleSessionId()
    $null = Invoke-ExploreNative -FilePath $Tool -Arguments @([string]$Session[0]) -TimeoutSeconds 60
    $Console = $ConsoleBefore
    for ($Poll = 0; $Poll -lt 30; $Poll++) {
        Start-Sleep -Seconds 1
        $Console = [long][DsoEffectSession]::WTSGetActiveConsoleSessionId()
        if ($Console -ne $Session[0]) { break }
    }
    $Shell = @(Get-E4A1ShellProcess -UserName 'dso' | Where-Object { $_.SessionId -eq $Session[0] })
    return [pscustomobject]@{ SessionId = [int]$Session[0]; ConsoleBefore = $ConsoleBefore; ConsoleAfter = $Console; Disconnected = ($ConsoleBefore -eq $Session[0] -and $Console -ne $Session[0] -and $Shell.Count -gt 0) }
}

function Wait-EffectNetwork {
    [CmdletBinding()]
    param([ValidateRange(1, 600)][int]$TimeoutSeconds = 120)
    $Watch = [System.Diagnostics.Stopwatch]::StartNew()
    $LastError = $null
    while ($Watch.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        $Client = New-Object System.Net.Sockets.TcpClient
        try { $Client.Connect('api.github.com', 443); return [pscustomobject]@{ Connected = $true; WaitedSeconds = [int]$Watch.Elapsed.TotalSeconds; Error = $null } }
        catch { $LastError = $_.Exception.Message }
        finally { $Client.Close() }
        Start-Sleep -Seconds 3
    }
    return [pscustomobject]@{ Connected = $false; WaitedSeconds = [int]$Watch.Elapsed.TotalSeconds; Error = $LastError }
}

function Get-EffectService {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Name)
    $Service = @(Get-Service -Name $Name -ErrorAction SilentlyContinue)
    return [pscustomobject]@{ Name = $Name; Exists = ($Service.Count -gt 0); Status = $(if ($Service.Count -gt 0) { [string]$Service[0].Status } else { $null }) }
}

function Get-EffectNetFx35 {
    [CmdletBinding()]
    param()
    $Entry = Read-ExploreRegistryValue -Path 'HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v3.5' -Name 'Install'
    return [pscustomobject]@{ KeyExists = $Entry.KeyExists; Install = $Entry.Value }
}

function Get-EffectDismEnableCount {
    # Ile razy DISM dostał polecenie włączenia składnika NetFx3 (linie „Executing command line” w dism.log).
    [CmdletBinding()]
    param()
    $Log = Join-Path $env:SystemRoot 'Logs\DISM\dism.log'
    if (-not (Test-Path -LiteralPath $Log)) { throw "Brak dziennika DISM '$Log'." }
    return [pscustomobject]@{ Count = @(Select-String -LiteralPath $Log -Pattern 'Executing command line:.*/Enable-Feature.*NetFx3').Count }
}

function Get-EffectUnknownFeature {
    Assert-EffectInsideVm
    $Result = Invoke-ExploreNative -FilePath (Join-Path $env:SystemRoot 'System32\dism.exe') -Arguments @('/Online', '/English', '/Get-FeatureInfo', '/FeatureName:DsoNieistniejacySkladnik') -TimeoutSeconds 300
    if ($Result.TimedOut -or $null -eq $Result.ExitCode) { throw "DISM nie zwrócił kodu: $($Result.Error)" }
    return [pscustomobject]@{ ExitCode = ('0x{0:X8}' -f [int]$Result.ExitCode); Output = [string]$Result.Stdout }
}

# --- sesja 'dso' ---

function Initialize-EffectDesktop {
    # Położenie i zaznaczenie ikon pulpitu przez interfejsy powłoki (IFolderView). UI Automation nie widzi ikon pulpitu, a stałe współrzędne w audycie
    # trafiły obok pliku i otworzyły menu pulpitu.
    [CmdletBinding()]
    param()
    if ('DsoEffectDesktop' -as [type]) { return }
    Add-Type -ReferencedAssemblies 'Microsoft.CSharp', 'System.Core' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class DsoEffectDesktop {
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
    [ComImport, Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IShellWindows {
        int Count { get; }
        [return: MarshalAs(UnmanagedType.IDispatch)] object Item([In, MarshalAs(UnmanagedType.Struct)] object index);
        [return: MarshalAs(UnmanagedType.IUnknown)] object NewEnum();
        void Register([MarshalAs(UnmanagedType.IDispatch)] object pid, int hwnd, int swClass, out int cookie);
        void RegisterPending(int threadId, [MarshalAs(UnmanagedType.Struct)] ref object loc, [MarshalAs(UnmanagedType.Struct)] ref object root, int swClass, out int cookie);
        void Revoke(int cookie);
        void OnNavigate(int cookie, [MarshalAs(UnmanagedType.Struct)] ref object loc);
        void OnActivated(int cookie, bool active);
        [return: MarshalAs(UnmanagedType.IDispatch)] object FindWindowSW([MarshalAs(UnmanagedType.Struct)] ref object loc, [MarshalAs(UnmanagedType.Struct)] ref object root, int swClass, out int hwnd, int options);
    }
    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServiceProvider { void QueryService(ref Guid service, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object result); }
    [ComImport, Guid("000214E2-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellBrowser {
        void GetWindow(out IntPtr hwnd); void M2(); void M3(); void M4(); void M5(); void M6(); void M7(); void M8(); void M9(); void M10(); void M11(); void M12();
        void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object view);
    }
    [ComImport, Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView {
        void M1(); void M2(); void M3();
        void Item(int index, out IntPtr pidl);
        void ItemCount(uint flags, out int count);
        void M6(); void M7(); void M8();
        void GetItemPosition(IntPtr pidl, out POINT point);
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHGetNameFromIDList(IntPtr pidl, uint sigdn, out IntPtr name);

    static object Desktop() {
        IShellWindows windows = (IShellWindows)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
        object loc = 0, root = null; int hwnd;
        object desktop = windows.FindWindowSW(ref loc, ref root, 8, out hwnd, 1);
        if (desktop == null) throw new InvalidOperationException("no desktop view");
        return desktop;
    }
    // "x|y|nazwa" każdej ikony; x, y = lewy górny róg ikony.
    public static string[] Items() {
        Guid sid = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"), iid = typeof(IShellBrowser).GUID;
        object browser, active;
        ((IServiceProvider)Desktop()).QueryService(ref sid, ref iid, out browser);
        ((IShellBrowser)browser).QueryActiveShellView(out active);
        IFolderView view = (IFolderView)active;
        int count; view.ItemCount(2, out count);
        var rows = new List<string>();
        for (int i = 0; i < count; i++) {
            IntPtr pidl; view.Item(i, out pidl);
            try {
                POINT p; IntPtr name;
                view.GetItemPosition(pidl, out p);
                SHGetNameFromIDList(pidl, 0x80018001, out name);
                rows.Add(p.X + "|" + p.Y + "|" + Marshal.PtrToStringUni(name));
                Marshal.FreeCoTaskMem(name);
            }
            finally { Marshal.FreeCoTaskMem(pidl); }
        }
        return rows.ToArray();
    }
    public static string[] SelectedPaths() {
        dynamic selected = ((dynamic)Desktop()).Document.SelectedItems();
        var rows = new List<string>();
        for (int i = 0; i < (int)selected.Count; i++) rows.Add((string)selected.Item(i).Path);
        return rows.ToArray();
    }
}
'@
}

function Initialize-EffectMenu {
    # Opóźnienie podmenu: wartość, której Windows używa w tej sesji (SPI_GETMENUSHOWDELAY), i zmierzony czas otwarcia podmenu własnego menu Win32.
    [CmdletBinding()]
    param()
    if ('DsoEffectMenu' -as [type]) { return }
    Add-Type -ReferencedAssemblies 'System.Windows.Forms', 'System.Drawing' -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
public static class DsoEffectMenu {
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll", SetLastError = true)] static extern bool SystemParametersInfo(uint action, uint param, out uint value, uint flags);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    public static int Delay() {
        uint value;
        if (!SystemParametersInfo(0x006A, 0, out value, 0)) throw new System.ComponentModel.Win32Exception();
        return (int)value;
    }
    static List<IntPtr> Menus() {
        uint own = (uint)Process.GetCurrentProcess().Id; var found = new List<IntPtr>();
        EnumWindows((h, l) => {
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid == own && IsWindowVisible(h)) { var s = new StringBuilder(64); GetClassName(h, s, 64); if (s.ToString() == "#32768") found.Add(h); }
            return true;
        }, IntPtr.Zero);
        return found;
    }
    // Milisekundy od najechania na pozycję do pokazania podmenu; -1 = nie otworzyło się w 5 s.
    public static int Measure() {
        int result = -1;
        using (var form = new Form()) {
            form.StartPosition = FormStartPosition.Manual; form.Location = new Point(300, 200); form.Size = new Size(320, 220); form.TopMost = true;
            form.Show(); form.Activate(); Application.DoEvents();
            SetCursorPos(5, 5);
            IntPtr owner = form.Handle;
            var menu = new ContextMenu(new[] { new MenuItem("Podmenu", new[] { new MenuItem("Pozycja") }), new MenuItem("Inna pozycja") });
            var worker = new Thread(() => {
                try {
                    for (int i = 0; i < 100 && Menus().Count == 0; i++) Thread.Sleep(20);
                    var open = Menus();
                    if (open.Count != 1) return;
                    Thread.Sleep(500);
                    RECT r; GetWindowRect(open[0], out r);
                    SetCursorPos(r.Left + 40, r.Top + 12); Thread.Sleep(5); SetCursorPos(r.Left + 42, r.Top + 13);
                    var watch = Stopwatch.StartNew();
                    while (watch.ElapsedMilliseconds < 5000) { if (Menus().Count > 1) { result = (int)watch.ElapsedMilliseconds; break; } Thread.Sleep(2); }
                }
                finally { for (int i = 0; i < 50; i++) { PostMessage(owner, 0x001F, IntPtr.Zero, IntPtr.Zero); Thread.Sleep(100); if (Menus().Count == 0) break; } }
            });
            worker.IsBackground = true; worker.Start();
            menu.Show(form, new Point(20, 20));
            worker.Join(10000);
        }
        return result;
    }
}
'@
}

function New-EffectStartContent {
    # Treść sekcji „Proponowane”/„Ostatnie”: świeży Windows nic w niej nie ma, więc jej nie pokazuje. Dwa nowe skróty i dwa otwarte pliki.
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'StartContent'; Shortcuts = @(); Files = @(); FileError = $null; Error = $null }
    try {
        $Shell = New-Object -ComObject WScript.Shell
        foreach ($Letter in 'A', 'B') {
            $Path = Join-Path ([Environment]::GetFolderPath('Programs')) "DSO Skutek $Letter.lnk"
            $Link = $Shell.CreateShortcut($Path)
            $Link.TargetPath = Join-Path $env:SystemRoot 'System32\charmap.exe'
            $Link.Arguments = "/$Letter"
            $Link.Save()
            if (-not (Test-Path -LiteralPath $Path)) { throw "skrót '$Path' nie powstał" }
            $Out.Shortcuts += $Path
        }
        try {
            foreach ($Number in 1, 2) {
                $File = Join-Path ([Environment]::GetFolderPath('MyDocuments')) "DSO Skutek $Number.txt"
                Set-Content -LiteralPath $File -Value 'test'
                Start-Process -FilePath $File
                Start-Sleep -Seconds 4
                $Out.Files += $File
            }
            Get-Process -Name 'Notepad' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
        }
        catch { $Out.FileError = $_.Exception.Message }   # same skróty wystarczały w audycie
        Start-Sleep -Seconds 10
    }
    catch { $Out.Error = $_.Exception.Message }
    return [pscustomobject]$Out
}

function Get-EffectFileMenu {
    # Prawy klik na pliku na pulpicie; jak Get-E4A1K2ContextMenu, ale z położeniem ikony i potwierdzeniem, że zaznaczony został ten plik.
    [CmdletBinding()]
    param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+\z')][string]$Label)
    Assert-EffectInsideVm
    $Name = 'dso-skutek.txt'
    $Out = [ordered]@{ Op = 'FileMenu'; Position = $null; FileSelected = $false; Selected = @(); NewWindows = @(); Classic = $false; Modern = $false; Shot = $null; Error = $null }
    $MenuPattern = '^(#32768|Microsoft\.UI\.Content\.PopupWindowSiteBridge|XamlExplorerHostIslandWindow)'
    $Shell = $null
    try {
        Close-E4A1K2Settings
        Initialize-EffectDesktop
        $Path = Join-Path ([Environment]::GetFolderPath('Desktop')) $Name
        if (-not (Test-Path -LiteralPath $Path)) { Set-Content -LiteralPath $Path -Value 'test' }
        $Shell = New-Object -ComObject Shell.Application
        $Shell.MinimizeAll(); Start-Sleep -Seconds 2
        # Menu z poprzedniej sondy: zamknąć, inaczej nowe okno o tej samej nazwie nie byłoby „nowe” (wtedy wynik to Unknown i ponowienie).
        for ($Try = 0; $Try -lt 5 -and @([E4A1User32]::Visible() -match $MenuPattern).Count -gt 0; $Try++) { [E4A1User32]::Press(0x1B); Start-Sleep -Seconds 1 }
        $Row = $null
        for ($Try = 0; $Try -lt 20 -and $null -eq $Row; $Try++) {
            $Row = @([DsoEffectDesktop]::Items() | Where-Object { ($_ -split '\|', 3)[2] -eq $Name }) | Select-Object -First 1
            if ($null -eq $Row) { Start-Sleep -Seconds 1 }
        }
        if ($null -eq $Row) { throw "ikony '$Name' nie ma na pulpicie" }
        $X, $Y = @(($Row -split '\|', 3)[0..1] | ForEach-Object { [int]$_ })
        $Out.Position = "$X,$Y"
        $Before = @([E4A1User32]::Visible())
        # Ikona ma 48 px, więc 24 px w głąb to jej środek.
        [E4A1User32]::RightClick($X + 24, $Y + 24)
        for ($Try = 0; $Try -lt 12; $Try++) { Start-Sleep -Milliseconds 500; $Out.NewWindows = @(Get-E4A1K2NewWindows -Before $Before); if (@($Out.NewWindows -match $MenuPattern).Count -gt 0) { break } }
        Start-Sleep -Seconds 1
        $Out.NewWindows = @(Get-E4A1K2NewWindows -Before $Before)
        $Out.Classic = [bool](@($Out.NewWindows | Where-Object { $_ -like '#32768 |*' }).Count -gt 0)
        $Out.Modern = [bool](@($Out.NewWindows | Where-Object { $_ -like 'Microsoft.UI.Content.PopupWindowSiteBridge*' -or $_ -like 'XamlExplorerHostIslandWindow*' }).Count -gt 0)
        $Out.Shot = Save-E4A1K2Shot -Label $Label
        [E4A1User32]::Press(0x1B); Start-Sleep -Seconds 1
        $Out.Selected = @([DsoEffectDesktop]::SelectedPaths())
        $Out.FileSelected = ($Out.Selected.Count -eq 1 -and $Out.Selected[0] -eq $Path)
    }
    catch { $Out.Error = $_.Exception.Message }
    finally { if ($null -ne $Shell) { try { $Shell.UndoMinimizeALL() } catch { $null = $_ } } }
    return [pscustomobject]$Out
}

function Get-EffectMenuDelay {
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'MenuDelay'; DelayMs = $null; OpenedMs = @(); MeasureError = $null; Shot = $null; Error = $null }
    try {
        Initialize-EffectMenu
        $Out.DelayMs = [DsoEffectMenu]::Delay()
        try { $Out.OpenedMs = @(foreach ($Try in 1..3) { [DsoEffectMenu]::Measure(); Start-Sleep -Milliseconds 500 }) } catch { $Out.MeasureError = $_.Exception.Message }
    }
    catch { $Out.Error = $_.Exception.Message }
    return [pscustomobject]$Out
}

function Close-EffectFolders {
    # Zamyka okna folderów (nie powłokę), żeby następna sonda czytała nowe okno.
    Assert-EffectInsideVm
    $Shell = New-Object -ComObject Shell.Application
    for ($Try = 0; $Try -lt 4; $Try++) {
        $Open = @($Shell.Windows())
        if ($Open.Count -eq 0) { return }
        foreach ($Window in $Open) { try { $Window.Quit() } catch { $null = $_ } }
        Start-Sleep -Seconds 1
    }
}

function Get-EffectFolderPath {
    # Ścieżki powłoki wszystkich okien i kart Eksploratora, prosto od niego (nie tytuły, bo te zależą od języka).
    Assert-EffectInsideVm
    $Shell = New-Object -ComObject Shell.Application
    return @(foreach ($Window in @($Shell.Windows())) { try { [string]$Window.Document.Folder.Self.Path } catch { $null = $_ } })
}

function New-EffectFiles {
    # Trzy pliki w folderze i na pulpicie: zwykły, ukryty, ukryty systemowy.
    Assert-EffectInsideVm
    $null = New-Item -ItemType Directory -Path 'C:\dso-pliki' -Force
    foreach ($Directory in 'C:\dso-pliki', [Environment]::GetFolderPath('Desktop')) {
        foreach ($Entry in @(@('zwykly.txt', 'Normal'), @('ukryty.txt', 'Hidden'), @('systemowy.txt', 'Hidden, System'))) {
            $Path = Join-Path $Directory $Entry[0]
            if (-not (Test-Path -LiteralPath $Path)) { Set-Content -LiteralPath $Path -Value 'test' }
            [System.IO.File]::SetAttributes($Path, [System.IO.FileAttributes]$Entry[1])
        }
    }
}

function Get-EffectFolder {
    # Nowe okno folderu z trzema plikami: nazwy elementów listy tak, jak pokazuje je Eksplorator (UIA).
    [CmdletBinding()]
    param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+\z')][string]$Label)
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'Folder'; Names = @(); Shot = $null; Error = $null }
    try {
        Close-E4A1K2Settings
        Close-EffectFolders
        New-EffectFiles
        Start-Process -FilePath (Join-Path $env:SystemRoot 'explorer.exe') -ArgumentList 'C:\dso-pliki'
        $AE = [System.Windows.Automation.AutomationElement]
        $IsItem = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)
        $Shell = New-Object -ComObject Shell.Application
        for ($Try = 0; $Try -lt 15 -and @($Out.Names -like 'zwykly*').Count -eq 0; $Try++) {
            Start-Sleep -Seconds 1
            foreach ($Window in @($Shell.Windows())) {
                $Path = $null
                try { $Path = [string]$Window.Document.Folder.Self.Path } catch { $null = $_ }
                if ($Path -eq 'C:\dso-pliki') { $Out.Names = @($AE::FromHandle([IntPtr][long]$Window.HWND).FindAll([System.Windows.Automation.TreeScope]::Descendants, $IsItem) | ForEach-Object { [string]$_.Current.Name }) }
            }
        }
        $Out.Shot = Save-E4A1K2Shot -Label $Label
    }
    catch { $Out.Error = $_.Exception.Message }
    finally { try { Close-EffectFolders } catch { $null = $_ } }
    return [pscustomobject]$Out
}

function Get-EffectDesktop {
    # Zrzut pulpitu. UIA nie widzi ikon pulpitu, więc nazwy ocenia człowiek; pulpit może czekać z odświeżeniem na F5.
    [CmdletBinding()]
    param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+\z')][string]$Label)
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'Desktop'; Shot = $null; Error = $null }
    $Shell = $null
    try {
        New-EffectFiles
        $Shell = New-Object -ComObject Shell.Application
        $Shell.MinimizeAll(); Start-Sleep -Seconds 2
        $Out.Shot = Save-E4A1K2Shot -Label $Label
    }
    catch { $Out.Error = $_.Exception.Message }
    finally { if ($null -ne $Shell) { try { $Shell.UndoMinimizeALL() } catch { $null = $_ } } }
    return [pscustomobject]$Out
}

function Get-EffectTaskbarIcon {
    # Przyciski paska z położeniem (UIA). Przycisk bez prostokąta nie jest na ekranie, więc go pomijamy.
    [CmdletBinding()]
    param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+\z')][string]$Label, [string]$Field)
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'TaskbarIcon'; Field = $Field; TrayLeft = $null; Buttons = @(); Shot = $null; Error = $null }
    try {
        $AE = [System.Windows.Automation.AutomationElement]
        $Tray = $AE::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, (New-Object System.Windows.Automation.PropertyCondition($AE::ClassNameProperty, 'Shell_TrayWnd')))
        if ($null -eq $Tray) { throw 'brak Shell_TrayWnd' }
        $Out.TrayLeft = [int]$Tray.Current.BoundingRectangle.Left
        $IsButton = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)
        $Out.Buttons = @(foreach ($Button in $Tray.FindAll([System.Windows.Automation.TreeScope]::Descendants, $IsButton)) {
                $Rect = $Button.Current.BoundingRectangle
                if (-not $Rect.IsEmpty) { [pscustomobject]@{ Id = [string]$Button.Current.AutomationId; Left = [int]$Rect.Left; Top = [int]$Rect.Top; Width = [int]$Rect.Width; Height = [int]$Rect.Height } }
            })
        $Out.Shot = Save-E4A1K2Shot -Label $Label
    }
    catch { $Out.Error = $_.Exception.Message }
    return [pscustomobject]$Out
}

function Get-EffectExplorerStart {
    # Trzy drogi do nowego Eksploratora: Win+E, nowa karta (Ctrl+T) w tym oknie i ikona na pasku.
    [CmdletBinding()]
    param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]+\z')][string]$Label)
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'ExplorerStart'; WinE = @(); Tab = @(); Icon = @(); Shot = $null; Error = $null }
    try {
        Close-E4A1K2Settings
        Close-EffectFolders
        [E4A1User32]::Combo(0x5B, 0x45); Start-Sleep -Seconds 4
        $Out.WinE = @(Get-EffectFolderPath)
        $Out.Shot = Save-E4A1K2Shot -Label $Label
        [E4A1User32]::Combo(0x11, 0x54); Start-Sleep -Seconds 3
        $Out.Tab = @(Get-EffectFolderPath)
        Close-EffectFolders
        $Icon = @((Get-EffectTaskbarIcon -Label "$Label-pasek").Buttons | Where-Object { $_.Id -like 'Appid: Microsoft.Windows.Explorer*' }) | Select-Object -First 1
        if ($null -eq $Icon) { throw 'brak ikony Eksploratora na pasku' }
        [void][E4A1User32]::SetCursorPos([int]($Icon.Left + $Icon.Width / 2), [int]($Icon.Top + $Icon.Height / 2)); Start-Sleep -Milliseconds 200
        [E4A1User32]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 60; [E4A1User32]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
        Start-Sleep -Seconds 4
        $Out.Icon = @(Get-EffectFolderPath)
    }
    catch { $Out.Error = $_.Exception.Message }
    finally { try { Close-EffectFolders } catch { $null = $_ } }
    return [pscustomobject]$Out
}

function New-EffectOtherStartInfo {
    # Proces drugiego konta w sesji 'dso' (CreateProcessWithLogonW). Wbudowany Administrator dostaje od razu pełny token, więc program startuje bez okna UAC.
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Op, [Parameter(Mandatory)][string]$FilePath, [string]$Arguments = '')
    $Info = New-Object System.Diagnostics.ProcessStartInfo
    $Info.FileName = $FilePath
    $Info.Arguments = $Arguments
    $Info.WorkingDirectory = Split-Path -Parent $FilePath
    $Info.UseShellExecute = $false
    $Info.CreateNoWindow = $true
    $Info.LoadUserProfile = $true
    $Info.Domain = $env:COMPUTERNAME
    $Info.UserName = [string]$Op.UserName
    $Info.Password = ConvertTo-SecureString -String ([string]$Op.Password) -AsPlainText -Force
    return $Info
}

function Start-EffectOtherExplorer {
    # Proces o nazwie explorer.exe na drugim koncie w sesji 'dso'; żyje do revertu VM.
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Op)
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'OtherExplorer'; ProcessId = $null; SessionId = $null; Owner = $null; Error = $null }
    try {
        $Directory = 'C:\dso\drugie-konto'
        $null = New-Item -ItemType Directory -Path $Directory -Force
        $Exe = Join-Path $Directory 'explorer.exe'
        if (-not (Test-Path -LiteralPath $Exe)) { Add-Type -OutputAssembly $Exe -OutputType ConsoleApplication -TypeDefinition 'public static class P { public static void Main() { System.Threading.Thread.Sleep(3600000); } }' }
        $Process = [System.Diagnostics.Process]::Start((New-EffectOtherStartInfo -Op $Op -FilePath $Exe))
        Start-Sleep -Seconds 3
        $Found = Get-CimInstance -ClassName Win32_Process -Filter "ProcessId=$($Process.Id)" -ErrorAction Stop
        if ($null -eq $Found) { throw 'proces drugiego konta od razu się zakończył' }
        $Out.ProcessId = $Process.Id
        $Out.SessionId = [int]$Found.SessionId
        $Out.Owner = [string](Invoke-CimMethod -InputObject $Found -MethodName GetOwner -ErrorAction Stop).User
        $OwnSession = [System.Diagnostics.Process]::GetCurrentProcess().SessionId
        if ($Found.Name -ne 'explorer.exe' -or $Out.SessionId -ne $OwnSession -or $Out.Owner -ne [string]$Op.UserName) { throw "nieoczekiwany proces: $($Found.Name), sesja $($Out.SessionId) (własna $OwnSession), konto $($Out.Owner)" }
    }
    catch { $Out.Error = $_.Exception.Message }
    return [pscustomobject]$Out
}

function Invoke-EffectOtherCli {
    # Program uruchomiony drugim kontem w sesji 'dso'. Po limicie proces zostaje (nic nie zabijamy), a wynik ma TimedOut.
    [CmdletBinding()]
    param([Parameter(Mandatory)]$Op)
    Assert-EffectInsideVm
    $Out = [ordered]@{ Op = 'OtherCli'; ExitCode = $null; TimedOut = $false; Json = $null; Error = $null }
    try {
        if (Test-Path -LiteralPath $Op.OutPath) { Remove-Item -LiteralPath $Op.OutPath -Force }
        $Process = [System.Diagnostics.Process]::Start((New-EffectOtherStartInfo -Op $Op -FilePath ([string]$Op.Exe) -Arguments (@($Op.Arguments) -join ' ')))
        if ($Process.WaitForExit([int]$Op.TimeoutSeconds * 1000)) { $Out.ExitCode = $Process.ExitCode } else { $Out.TimedOut = $true }
        if (Test-Path -LiteralPath $Op.OutPath) { $Out.Json = [System.IO.File]::ReadAllText([string]$Op.OutPath, [System.Text.Encoding]::UTF8) }
    }
    catch { $Out.Error = $_.Exception.Message }
    return [pscustomobject]$Out
}

function Invoke-EffectOps {
    # Operacje jednej sondy po kolei; błąd operacji jest daną (pole Error), nie przerywa pozostałych.
    [CmdletBinding()]
    param([Parameter(Mandatory)][AllowEmptyCollection()][object[]]$Ops)
    Assert-EffectInsideVm
    Initialize-E4A1K2Native
    foreach ($Op in $Ops) {
        $Label = [string]$Op.Label
        try {
            switch ([string]$Op.Op) {
                'ContextMenu' { Get-E4A1K2ContextMenu -Label $Label }
                'FileMenu' { Get-EffectFileMenu -Label $Label }
                'Start' { Get-E4A1K2Start -Label $Label }
                'Taskbar' { Get-E4A1K2Taskbar -Label $Label }
                'TaskbarMenu' { Get-E4A1K2TaskbarMenu -Label $Label }
                'Search' { Get-E4A1K2Search -Query ([string]$Op.Query) -Label $Label }
                'MenuDelay' { Get-EffectMenuDelay }
                'Folder' { Get-EffectFolder -Label $Label }
                'Desktop' { Get-EffectDesktop -Label $Label }
                'TaskbarIcon' { Get-EffectTaskbarIcon -Label $Label -Field ([string]$Op.Field) }
                'ExplorerStart' { Get-EffectExplorerStart -Label $Label }
                'StartContent' { New-EffectStartContent }
                'OtherExplorer' { Start-EffectOtherExplorer -Op $Op }
                'OtherCli' { Invoke-EffectOtherCli -Op $Op }
                default { throw "Nieznana operacja '$($Op.Op)'." }
            }
        }
        catch { [pscustomobject]@{ Op = [string]$Op.Op; Shot = $null; Error = $_.Exception.Message } }
    }
    Close-E4A1K2Settings
}

# ---------------------------------------------------------------------------------------------------------------------
# Strona hosta.
# ---------------------------------------------------------------------------------------------------------------------

function ConvertTo-EffectDefinitionText {
    # Definicje funkcji z tego skryptu, ExploreCommon i sond E4A1 jako tekst.
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)][string[]]$Name)
    $Parts = foreach ($Function in $Name) {
        $Definition = if ($script:EffectE4A1Definitions.ContainsKey($Function)) { $script:EffectE4A1Definitions[$Function] } else { (Get-Command -Name $Function -CommandType Function -ErrorAction Stop).Definition }
        "function $Function {`n$Definition`n}"
    }
    return ($Parts -join "`n`n")
}

function Get-EffectGuestScript {
    [CmdletBinding()]
    [OutputType([string])]
    param()
    return (ConvertTo-EffectDefinitionText -Name (@(Get-ExploreCommonRemoteFunctionNames) + @('Get-E4A1ShellProcess', 'Assert-EffectInsideVm', 'Get-EffectMachine', 'Get-EffectMenuKeys', 'Remove-EffectJournal',
                'Initialize-EffectSession', 'Invoke-EffectRelogon', 'Invoke-EffectDisconnect', 'Wait-EffectNetwork', 'Get-EffectService', 'Get-EffectNetFx35', 'Get-EffectDismEnableCount', 'Get-EffectUnknownFeature')))
}

function Get-EffectSessionScript {
    # Skrypt zadania w sesji 'dso': operacje z pliku JSON, wynik przez plik tymczasowy (host czeka na nazwę docelową).
    [CmdletBinding()]
    [OutputType([string])]
    param()
    $Names = @($script:EffectE4A1Definitions.Keys | Where-Object { $_ -ne 'Get-E4A1ShellProcess' } | Sort-Object) + @('Assert-EffectInsideVm', 'Initialize-EffectDesktop', 'Initialize-EffectMenu', 'New-EffectStartContent',
        'Get-EffectFileMenu', 'Get-EffectMenuDelay', 'Close-EffectFolders', 'Get-EffectFolderPath', 'New-EffectFiles', 'Get-EffectFolder', 'Get-EffectDesktop', 'Get-EffectTaskbarIcon', 'Get-EffectExplorerStart', 'New-EffectOtherStartInfo', 'Start-EffectOtherExplorer', 'Invoke-EffectOtherCli', 'Invoke-EffectOps')
    $Header = @'
param([Parameter(Mandatory)][string]$ResultFile, [Parameter(Mandatory)][string]$OpsFile)
$ErrorActionPreference = 'Stop'
'@
    $Main = @'
$Document = [ordered]@{ Ok = $false; Error = $null; Results = @() }
try {
    $Parsed = Get-Content -LiteralPath $OpsFile -Raw -Encoding UTF8 | ConvertFrom-Json
    $Ops = @(foreach ($Entry in $Parsed) { $Entry })
    $Document.Results = @(Invoke-EffectOps -Ops $Ops)
    $Document.Ok = $true
}
catch { $Document.Error = $_.Exception.Message }
$Temporary = $ResultFile + '.tmp'
$Document | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $Temporary -Encoding UTF8
Move-Item -LiteralPath $Temporary -Destination $ResultFile -Force
'@
    return ($Header + "`n`n" + (ConvertTo-EffectDefinitionText -Name $Names) + "`n`n" + $Main)
}

function Get-EffectOcrEngine {
    # Rozpoznawanie tekstu wbudowane w Windows (WinRT, tylko Windows PowerShell 5.1); $null, gdy nie ma go dla języków użytkownika.
    [CmdletBinding()]
    param()
    $null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
    return [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
}

function Test-EffectOcr {
    [CmdletBinding()]
    [OutputType([bool])]
    param()
    if ($PSVersionTable.PSEdition -ne 'Desktop') { return $false }
    try { return ($null -ne (Get-EffectOcrEngine)) } catch { return $false }
}

function Get-EffectScreenText {
    # Linie tekstu zrzutu. Obraz powiększony dwa razy: przy 1024x768 litery menu są dla rozpoznawania za małe.
    [CmdletBinding()]
    [OutputType([string[]])]
    param([Parameter(Mandatory)][string]$Path)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Brak zrzutu '$Path'." }
    Add-Type -AssemblyName System.Drawing
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $Engine = Get-EffectOcrEngine
    if ($null -eq $Engine) { throw 'Windows na tym komputerze nie ma rozpoznawania tekstu dla języka użytkownika.' }
    $null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Foundation, ContentType = WindowsRuntime]
    $AsTask = @([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
    $Await = {
        param($Operation, [type]$Type)
        $Task = $AsTask.MakeGenericMethod($Type).Invoke($null, @($Operation))
        if (-not $Task.Wait(30000)) { throw 'rozpoznawanie tekstu nie skończyło w 30 s' }
        return $Task.Result
    }
    $Stream = New-Object System.IO.MemoryStream
    try {
        $Source = [System.Drawing.Bitmap]::FromFile($Path)
        try {
            $Large = New-Object System.Drawing.Bitmap(($Source.Width * 2), ($Source.Height * 2))
            try {
                $Graphics = [System.Drawing.Graphics]::FromImage($Large)
                try { $Graphics.InterpolationMode = 'HighQualityBicubic'; $Graphics.DrawImage($Source, 0, 0, $Large.Width, $Large.Height) } finally { $Graphics.Dispose() }
                $Large.Save($Stream, [System.Drawing.Imaging.ImageFormat]::Bmp)
            }
            finally { $Large.Dispose() }
        }
        finally { $Source.Dispose() }
        $Stream.Position = 0
        $Decoder = & $Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync([System.IO.WindowsRuntimeStreamExtensions]::AsRandomAccessStream($Stream))) ([Windows.Graphics.Imaging.BitmapDecoder])
        $Bitmap = & $Await ($Decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
        $Result = & $Await ($Engine.RecognizeAsync($Bitmap)) ([Windows.Media.Ocr.OcrResult])
        return [string[]]@($Result.Lines | ForEach-Object { [string]$_.Text })
    }
    finally { $Stream.Dispose() }
}

function Resolve-EffectItems {
    # Wybrane elementy w stałej kolejności; odmowa, zanim VM zostanie ruszona. Lista „a,b” w jednym napisie (powershell.exe -File) też działa.
    [CmdletBinding()]
    [OutputType([string[]])]
    param([AllowNull()][AllowEmptyCollection()][string[]]$Item, [Parameter(Mandatory)][string]$VmName, [string]$PreviousBuildDirectory)
    $All = @(Get-EffectItemInfo)
    $IsPro = (Get-DsoVmDefinition -VmName $VmName).Edition -eq 'Pro'
    $Wanted = @($Item | Where-Object { $_ } | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    foreach ($Name in $Wanted) { if (@($All | ForEach-Object { $_.Name }) -notcontains $Name) { throw "Nieznany element '$Name'. Znane: $(@($All | ForEach-Object { $_.Name }) -join ', ')." } }
    $Selected = if ($Wanted.Count -gt 0) { @($All | Where-Object { $Wanted -contains $_.Name }) } else { @($All | Where-Object { $IsPro -or -not $_.ProOnly }) }
    foreach ($Info in $Selected) {
        if ($Info.ProOnly -and -not $IsPro) { throw "Element '$($Info.Name)' działa tylko na Pro (Home nie ma tsdiscon.exe); VM '$VmName' to Home." }
        if ($Info.NeedsPrevious -and -not $PreviousBuildDirectory) { throw "Element '$($Info.Name)' wymaga -PreviousBuildDirectory (rozpakowane poprzednie wydanie)." }
    }
    return [string[]]@($Selected | ForEach-Object { $_.Name })
}

function Resolve-EffectBuildDirectory {
    # Katalog z DSOptimizer.exe: podany albo jego podkatalog DSOptimizer (układ zipa). Nigdy z repo, bo bin zmienia się w trakcie przebiegu.
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)][AllowEmptyString()][string]$Path, [Parameter(Mandatory)][string]$RepoRoot)
    if ([string]::IsNullOrWhiteSpace($Path)) { throw 'Podaj katalog buildu (kopia poza repo).' }
    $Full = [System.IO.Path]::GetFullPath($Path).TrimEnd('\')
    $Root = [System.IO.Path]::GetFullPath($RepoRoot).TrimEnd('\')
    if (("$Full\").StartsWith("$Root\", [System.StringComparison]::OrdinalIgnoreCase)) { throw "Katalog buildu '$Full' leży w repo; użyj kopii poza repo." }
    foreach ($Candidate in $Full, (Join-Path $Full 'DSOptimizer')) { if (Test-Path -LiteralPath (Join-Path $Candidate 'DSOptimizer.exe') -PathType Leaf) { return $Candidate } }
    throw "Brak DSOptimizer.exe w '$Full'."
}

function Assert-EffectVmReady {
    # Przed try: cudzego przebiegu nie wolno cofnąć ani wyłączyć.
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$VmName, [Parameter(Mandatory)][string]$CheckpointName)
    $State = [string](Get-VM -Name $VmName -ErrorAction Stop).State
    if ($State -ne 'Off') { throw "VM '$VmName' jest w stanie '$State', a nie 'Off'. Może trwać na niej inny przebieg, więc nic nie zostało zmienione." }
    $Names = @(Get-VMSnapshot -VMName $VmName -ErrorAction Stop | ForEach-Object { [string]$_.Name })
    foreach ($Needed in $CheckpointName, 'czysta-26H2') { if ($Names -notcontains $Needed) { throw "VM '$VmName' nie ma checkpointu '$Needed'." } }
}

function Invoke-EffectGuest {
    # Jedna funkcja gościa przez PowerShell Direct; wynik jako JSON, żeby nie wracały obiekty z polami zdalnej sesji.
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][string]$Name, [hashtable]$Arguments = @{})
    Assert-DsoVmLiveAllowed
    $Remote = {
        param([string]$Definitions, [string]$Function, [hashtable]$Parameters)
        $ErrorActionPreference = 'Stop'
        . ([scriptblock]::Create($Definitions))
        & $Function @Parameters | ConvertTo-Json -Depth 6
    }
    $Raw = @(Invoke-Command -Session $Context.Session -ScriptBlock $Remote -ArgumentList @($Context.GuestScript, $Name, $Arguments) -ErrorAction Stop)
    $Text = [string]($Raw | Where-Object { $_ -is [string] } | Select-Object -Last 1)
    if ([string]::IsNullOrWhiteSpace($Text)) { throw "$Name nie zwróciła wyniku." }
    return ($Text | ConvertFrom-Json)
}

function Invoke-EffectSession {
    # Operacje w sesji 'dso'. Hasło drugiego konta dokładane jest dopiero tutaj, więc nie trafia do planu ani do effect.json.
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9-]+\z')][string]$Name, [Parameter(Mandatory)][object[]]$Ops, [int]$TimeoutSeconds = 0)
    $Sent = @(foreach ($Op in $Ops) {
            $Copy = @{} + $Op
            if ('OtherExplorer', 'OtherCli' -contains $Op.Op) { $Copy.UserName = $Context.Credential.UserName; $Copy.Password = $Context.Credential.GetNetworkCredential().Password }
            $Copy
        })
    if ($TimeoutSeconds -le 0) { $TimeoutSeconds = [Math]::Min(900, 120 + 90 * $Sent.Count) }
    $OpsName = "Effect-$Name-ops.json"
    $Text = Invoke-DsoUserSessionScript -Session $Context.Session -Layout $Context.Layout -Name "Effect-$Name" -ScriptText $Context.SessionScript -ArgumentText "-OpsFile $($Context.Layout.Out)\$OpsName" `
        -DataFiles @{ $OpsName = (ConvertTo-Json -InputObject $Sent -Depth 6) } -TimeoutSeconds $TimeoutSeconds
    if ([string]::IsNullOrWhiteSpace($Text)) { throw "Sonda '$Name' nie zwróciła wyniku." }
    $Document = $Text | ConvertFrom-Json
    if (-not $Document.Ok) { throw "Sonda '$Name': $($Document.Error)" }
    return @($Document.Results)
}

function Copy-EffectShots {
    # Zrzuty z VM na host i usunięcie ich w VM (kolejne kopiowanie bierze tylko nowe).
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context)
    $null = Copy-ExploreRawFiles -Session $Context.Session -Destination $Context.ShotDirectory -Source 'C:\dso\e4a1\shots'
    Invoke-Command -Session $Context.Session -ScriptBlock { Remove-Item -Path 'C:\dso\e4a1\shots\*.png' -Force -ErrorAction SilentlyContinue }
}

function Invoke-EffectProbe {
    # Sonda ekranu z ponowieniami. Każda próba zostaje w wyniku; pola obserwacji pochodzą z ostatniej.
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][hashtable]$Step)
    $RetryOn = @('Unknown') + @(if ($Step.ContainsKey('RetryOn')) { $Step.RetryOn })
    $MaxAttempts = if ($Step.ContainsKey('MaxAttempts')) { [int]$Step.MaxAttempts } else { 4 }
    $Attempts = @()
    $States = $null
    for ($Number = 1; $Number -le $MaxAttempts; $Number++) {
        $Ops = @(foreach ($Op in $Step.Ops) { $Copy = @{} + $Op; $Copy.Label = "$($Context.Item)-$($Step.Key)-$Number-$($Op.Op)".ToLowerInvariant(); $Copy })
        $Results = @(Invoke-EffectSession -Context $Context -Name "$($Step.Key)-$Number" -Ops $Ops)
        $Texts = @{}
        $TextErrors = @()
        $Shots = @($Results | ForEach-Object { [string](Get-EffectProperty -InputObject $_ -Name 'Shot') } | Where-Object { $_ })
        if ($Shots.Count -gt 0) {
            Copy-EffectShots -Context $Context
            foreach ($Shot in $Shots) { try { $Texts[$Shot] = @(Get-EffectScreenText -Path (Join-Path $Context.ShotDirectory $Shot)) } catch { $TextErrors += "${Shot}: $($_.Exception.Message)" } }
        }
        $States = ConvertTo-EffectStates -Results $Results -Texts $Texts
        $Attempts += [pscustomobject]@{ At = (Get-Date).ToString('o'); States = $States; Results = $Results; Text = $Texts; TextErrors = $TextErrors }
        # Wersja menu to opis, nie wynik: w klasycznym menu zawsze jest Unknown.
        $Unsettled = @($States.Keys | Where-Object { $_ -ne 'MenuVersion' -and $RetryOn -contains [string]$States[$_] })
        if ($Unsettled.Count -eq 0 -or $Number -eq $MaxAttempts) { break }
        Start-Sleep -Seconds 20
    }
    $Out = [ordered]@{}
    foreach ($Key in $States.Keys) { $Out[$Key] = $States[$Key] }
    $Out.Attempts = $Attempts
    return [pscustomobject]$Out
}

function Save-EffectReport {
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][string]$Key, [AllowNull()][string]$Json)
    if ([string]::IsNullOrEmpty($Json)) { return }
    $null = New-Item -ItemType Directory -Path $Context.CliDirectory -Force
    [System.IO.File]::WriteAllText((Join-Path $Context.CliDirectory "$($Context.Item)-$Key.json"), $Json, (New-Object System.Text.UTF8Encoding($true)))
}

function Get-EffectCliArguments {
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Step, [Parameter(Mandatory)][string]$OutPath)
    $Parameters = @{ Command = $Step.Command; OutPath = $OutPath }
    if ($Step.Command -eq 'install-apps') { $Parameters.AppIds = @($Step.Id) }
    elseif ($Step.ContainsKey('Id')) { $Parameters.TweakId = $Step.Id }
    # Ochrona systemu na VM jest wyłączona, więc wymagany punkt przywracania zatrzymałby zmianę.
    if ($Step.Command -eq 'apply') { $Parameters.RestorePoint = 'skip' }
    return @(ConvertTo-DsoCliArguments @Parameters)
}

function Invoke-EffectCli {
    # Program jako 'dso' z podniesionym tokenem, w jego sesji.
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][hashtable]$Step)
    $OutPath = "$($Context.Layout.Out)\cli-$($Step.Key).json"
    $Timeout = if ($Step.ContainsKey('TimeoutSeconds')) { [int]$Step.TimeoutSeconds } else { 300 }
    $Result = Invoke-DsoCli -Session $Context.Session -ExePath $Context.Layout.Exe -Arguments @(Get-EffectCliArguments -Step $Step -OutPath $OutPath) -OutPath $OutPath -RunAsUser 'dso' -Language $Context.Language -TimeoutSeconds $Timeout
    Save-EffectReport -Context $Context -Key $Step.Key -Json $Result.Json
    # Nowa powłoka potrzebuje chwili na pulpit, pasek i menu Start.
    if ($Step.ContainsKey('Id') -and $Step.Id -eq 'tools.restart-explorer') { Start-Sleep -Seconds 15 }
    return (ConvertTo-EffectCliObservation -Result $Result -UserSid $Context.UserSid)
}

function Invoke-EffectOtherAccountCli {
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][hashtable]$Step)
    $OutPath = "$($Context.Layout.Out)\cli-$($Step.Key).json"
    $Arguments = @(Get-EffectCliArguments -Step $Step -OutPath $OutPath) + @('--lang', $Context.Language)
    $Raw = @(Invoke-EffectSession -Context $Context -Name $Step.Key -Ops @(@{ Op = 'OtherCli'; Exe = $Context.Layout.Exe; Arguments = $Arguments; OutPath = $OutPath; TimeoutSeconds = 300 }) -TimeoutSeconds 420)[0]
    if ($Raw.Error) { throw "Program na drugim koncie nie wystartował: $($Raw.Error)" }
    $Report = if ($Raw.Json) { $Raw.Json | ConvertFrom-Json } else { $null }
    Save-EffectReport -Context $Context -Key $Step.Key -Json $Raw.Json
    return (ConvertTo-EffectCliObservation -UserSid $Context.UserSid -Result ([pscustomobject]@{ ExitCode = $Raw.ExitCode; TimedOut = $Raw.TimedOut; Report = $Report; ReportError = $null }))
}

function Invoke-EffectStep {
    # Jeden krok planu -> obserwacja ($null dla podmiany buildu).
    [CmdletBinding()]
    param([Parameter(Mandatory)][hashtable]$Context, [Parameter(Mandatory)][hashtable]$Step)
    switch ($Step.Do) {
        'build' {
            $Directory = if ($Step.Build -eq 'previous') { $Context.PreviousBuildDirectory } else { $Context.BuildDirectory }
            $null = Copy-DsoBuildToVm -Session $Context.Session -BuildDirectory $Directory -CatalogPath $Context.CatalogPath -Layout $Context.Layout
            return $null
        }
        'probe' { return (Invoke-EffectProbe -Context $Context -Step $Step) }
        'cli' { return (Invoke-EffectCli -Context $Context -Step $Step) }
        'othercli' { return (Invoke-EffectOtherAccountCli -Context $Context -Step $Step) }
        'menukeys' { return (Invoke-EffectGuest -Context $Context -Name 'Get-EffectMenuKeys' -Arguments @{ UserSid = $Context.UserSid }) }
        'removejournal' { return (Invoke-EffectGuest -Context $Context -Name 'Remove-EffectJournal') }
        'relogon' { $Out = Invoke-EffectGuest -Context $Context -Name 'Invoke-EffectRelogon'; Start-Sleep -Seconds 45; return $Out }
        'disconnect' { return (Invoke-EffectGuest -Context $Context -Name 'Invoke-EffectDisconnect') }
        'network' {
            Connect-VMNetworkAdapter -VMName $Context.VmName -SwitchName 'Default Switch' -ErrorAction Stop
            $Out = Invoke-EffectGuest -Context $Context -Name 'Wait-EffectNetwork'
            if (-not $Out.Connected) { throw "VM nie ma połączenia z internetem: $(Get-EffectProperty -InputObject $Out -Name 'Error')" }
            return $Out
        }
        'service' { return (Invoke-EffectGuest -Context $Context -Name 'Get-EffectService' -Arguments @{ Name = $Step.Name }) }
        'netfx35' { return (Invoke-EffectGuest -Context $Context -Name 'Get-EffectNetFx35') }
        'dismenable' {
            $Count = [int](Invoke-EffectGuest -Context $Context -Name 'Get-EffectDismEnableCount').Count
            $Out = [pscustomobject]@{ Count = $Count; Started = ($Count -gt $Context.DismEnableCount) }
            $Context.DismEnableCount = $Count
            return $Out
        }
        'dismunknown' { return (Invoke-EffectGuest -Context $Context -Name 'Get-EffectUnknownFeature') }
        default { throw "Nieznany krok '$($Step.Do)'." }
    }
}

function Invoke-EffectItem {
    # Jeden element: checkpoint -> start -> kroki -> ZAWSZE revert do 'czysta-26H2', odłączenie karty i kontrola stanu. Błąd kroku jest wynikiem
    # (Fail z przyczyną), a Stop = nie wolno zaczynać następnego elementu.
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$Item,
        [Parameter(Mandatory)][ValidateSet('DSO-EN-Home', 'DSO-EN-Pro', 'DSO-PL-Pro', 'DSO-PL-Home')][string]$VmName,
        [Parameter(Mandatory)][string]$CheckpointName,
        [Parameter(Mandatory)][string]$BuildDirectory,
        [AllowEmptyString()][string]$PreviousBuildDirectory,
        [Parameter(Mandatory)][string]$OutDirectory,
        [int]$ReadyTimeoutSeconds = 1200
    )
    Assert-DsoVmLiveAllowed
    Assert-EffectVmReady -VmName $VmName -CheckpointName $CheckpointName
    $Info = @(Get-EffectItemInfo | Where-Object { $_.Name -eq $Item })[0]
    $VmDirectory = Join-Path $OutDirectory $VmName
    $Context = @{
        Item = $Item; VmName = $VmName; Language = (Get-DsoVmDefinition -VmName $VmName).Language; Session = $null; Credential = (Get-DsoVmCredential -VmName $VmName); UserSid = $null
        Layout = (Get-DsoVmLayout); CatalogPath = (Join-Path (Get-DsoRepoRoot) 'tests\vm\catalog\vm-test-catalog.json'); BuildDirectory = $BuildDirectory; PreviousBuildDirectory = $PreviousBuildDirectory
        ShotDirectory = (Join-Path $VmDirectory "shots\$Item"); CliDirectory = (Join-Path $VmDirectory 'cli'); GuestScript = (Get-EffectGuestScript); SessionScript = (Get-EffectSessionScript); DismEnableCount = 0
    }
    $StartedAt = Get-Date
    $Observations = [ordered]@{}
    $Machine = $null
    $Errors = @()
    $Stop = $false
    $Where = 'start VM'
    try {
        Restore-VmCleanState -VmName $VmName -CheckpointName $CheckpointName
        Start-VM -Name $VmName -ErrorAction Stop
        $Context.Session = Wait-VmReady -VmName $VmName -Credential $Context.Credential -TimeoutSeconds $ReadyTimeoutSeconds
        $Machine = Invoke-EffectGuest -Context $Context -Name 'Get-EffectMachine'
        $Context.UserSid = [string]$Machine.UserSid
        # Chwila na dokończenie logowania: pasek, widżety, menu Start, rejestracja winget.
        Start-Sleep -Seconds 45
        foreach ($Step in @(Get-EffectPlan -Item $Item -Language $Context.Language)) {
            $Where = Format-EffectStep -Step $Step
            Write-Host "$(Get-Date -Format 'HH:mm:ss') $VmName $Item – $Where"
            $Observation = Invoke-EffectStep -Context $Context -Step $Step
            if ($null -ne $Observation) { $Observations[$Step.Key] = $Observation }
            # Bez tego, co ma zniknąć, dalszy przebieg niczego nie dowodzi.
            if ($Info.Precondition -and $Step.Key -eq 'before' -and [string](Get-EffectProperty -InputObject $Observation -Name $Info.Precondition) -eq 'Absent') { break }
        }
    }
    catch {
        $Errors += "${Where}: $($_.Exception.Message)"
        if (Test-VmAuthFailure -Exception $_.Exception) { $Stop = $true }
    }
    finally {
        if ($null -ne $Context.Session) { Remove-PSSession -Session $Context.Session -ErrorAction SilentlyContinue }
        $Cleanup = Complete-ExploreVmCleanup -VmName $VmName -CheckpointName 'czysta-26H2'
        if (-not $Cleanup.Ok) { $Errors += "sprzątanie VM: $(@($Cleanup.Problems) -join ' | ')"; $Stop = $true }
    }
    $Verdict = Get-EffectVerdict -Item $Item -Observations $Observations
    return [pscustomobject][ordered]@{
        Item = $Item; Verdict = $(if ($Errors.Count -gt 0) { 'Fail' } else { $Verdict.Verdict }); Reasons = @($Verdict.Reasons); Scope = $Verdict.Scope
        Error = $(if ($Errors.Count -gt 0) { $Errors -join ' | ' } else { $null }); Stop = $Stop
        StartedAt = $StartedAt.ToString('o'); FinishedAt = (Get-Date).ToString('o'); Machine = $Machine; Observations = $Observations; Cleanup = $Cleanup
    }
}

function Invoke-EffectCheck {
    # Elementy po kolei; effect.json po każdym, więc przerwany przebieg nie gubi wyników.
    [CmdletBinding()]
    param([Parameter(Mandatory)][string[]]$Items, [Parameter(Mandatory)][hashtable]$Arguments)
    $Existing = Join-Path (Join-Path $Arguments.OutDirectory $Arguments.VmName) 'effect.json'
    if (Test-Path -LiteralPath $Existing) { throw "'$Existing' już istnieje; podaj inny -OutDirectory, żeby nie nadpisać wyniku." }
    $Results = @()
    $Path = $null
    $StopReason = $null
    foreach ($Name in $Items) {
        $Result = $null
        $Problem = if ($StopReason) { "nie uruchomiono: $StopReason" } else { $null }
        if (-not $Problem) {
            try { $Result = Invoke-EffectItem -Item $Name @Arguments }
            catch { $Problem = "nie uruchomiono: $($_.Exception.Message)"; $StopReason = $_.Exception.Message }
        }
        if ($null -eq $Result) { $Result = [pscustomobject][ordered]@{ Item = $Name; Verdict = 'Fail'; Reasons = @(); Scope = $null; Error = $Problem; Stop = $true; Observations = @{} } }
        elseif ($Result.Stop) { $StopReason = "element '$Name' zostawił problem: $($Result.Error)" }
        $Results += $Result
        $Path = Save-ExploreResult -OutDirectory $Arguments.OutDirectory -VmName $Arguments.VmName -FileName 'effect.json' -Result ([ordered]@{
                schema = 1; vmName = $Arguments.VmName; checkpoint = $Arguments.CheckpointName; buildDirectory = $Arguments.BuildDirectory; previousBuildDirectory = $Arguments.PreviousBuildDirectory; items = $Results })
        Write-Host "$(Get-Date -Format 'HH:mm:ss') $($Arguments.VmName) $(Format-EffectResult -Result $Result)"
    }
    return [pscustomobject]@{ Results = $Results; Path = $Path }
}

function Format-EffectResult {
    [CmdletBinding()]
    [OutputType([string])]
    param([Parameter(Mandatory)]$Result)
    $Details = @($Result.Scope) + @($Result.Error) + @($Result.Reasons) | Where-Object { $_ }
    return "$($Result.Item): $($Result.Verdict)$(if (@($Details).Count -gt 0) { " – $(@($Details) -join '; ')" })"
}

# Przy dot-sourcingu (testy) tylko definicje; przebieg tylko przy zwykłym wywołaniu skryptu.
if ($MyInvocation.InvocationName -ne '.') {
    $ExitCode = 1
    try {
        Set-StrictMode -Version Latest
        $ErrorActionPreference = 'Stop'
        foreach ($Required in 'VmName', 'CheckpointName', 'BuildDirectory', 'OutDirectory') { if (-not $PSBoundParameters.ContainsKey($Required)) { throw "Brak parametru -$Required." } }
        $RepoRoot = Get-DsoRepoRoot
        $OutDirectory = Assert-ExploreOutDirectory -Path $OutDirectory -RepoRoot $RepoRoot
        $BuildDirectory = Resolve-EffectBuildDirectory -Path $BuildDirectory -RepoRoot $RepoRoot
        if ($PreviousBuildDirectory) { $PreviousBuildDirectory = Resolve-EffectBuildDirectory -Path $PreviousBuildDirectory -RepoRoot $RepoRoot }
        $VmName = (Get-DsoVmDefinition -VmName $VmName).Name
        $Items = @(Resolve-EffectItems -Item $Item -VmName $VmName -PreviousBuildDirectory $PreviousBuildDirectory)
        $RunArguments = @{ VmName = $VmName; CheckpointName = $CheckpointName; BuildDirectory = $BuildDirectory; PreviousBuildDirectory = $PreviousBuildDirectory; OutDirectory = $OutDirectory; ReadyTimeoutSeconds = $ReadyTimeoutSeconds }
        if ($ShowPlan) {
            $Language = (Get-DsoVmDefinition -VmName $VmName).Language
            $Shown = [ordered]@{ VmName = $VmName; CheckpointName = $CheckpointName; BuildDirectory = $BuildDirectory; PreviousBuildDirectory = $PreviousBuildDirectory; OutDirectory = $OutDirectory
                Items = @($Items | ForEach-Object { $Name = $_; [ordered]@{ Name = $Name; Mode = @(Get-EffectItemInfo | Where-Object { $_.Name -eq $Name })[0].Mode
                            Steps = @(Get-EffectPlan -Item $Name -Language $Language | ForEach-Object { Format-EffectStep -Step $_ }); Rules = (Get-EffectRules -Item $Name) } }) }
            $Shown | ConvertTo-Json -Depth 6
            exit 0
        }
        if (-not (Test-EffectOcr)) { throw 'Rozpoznawanie tekstu ze zrzutów nie działa: uruchom Windows PowerShell 5.1 na Windows z językiem, który je ma (np. polski albo angielski).' }
        $Principal = New-Object System.Security.Principal.WindowsPrincipal([System.Security.Principal.WindowsIdentity]::GetCurrent())
        if (-not $Principal.IsInRole([System.Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Uruchom skrypt w sesji PowerShell jako administrator (Hyper-V i PowerShell Direct tego wymagają).' }
        Write-Host "Wyniki: $OutDirectory; VM: $VmName; elementy: $($Items -join ', ')"
        $Outcome = Invoke-EffectCheck -Items $Items -Arguments $RunArguments
        Write-Host "Zapisano: $($Outcome.Path)"
        foreach ($Result in $Outcome.Results) { Write-Host "  $(Format-EffectResult -Result $Result)" -ForegroundColor $(if ($Result.Verdict -eq 'Fail') { 'Red' } else { 'Gray' }) }
        $ExitCode = Get-EffectExitCode -Results @($Outcome.Results)
    }
    catch {
        Write-Host "BŁĄD: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host $_.ScriptStackTrace -ForegroundColor DarkGray
        $ExitCode = 1
    }
    exit $ExitCode
}
