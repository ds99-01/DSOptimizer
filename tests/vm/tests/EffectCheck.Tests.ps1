BeforeDiscovery {
    $script:HasHyperV = [bool](Get-Module -ListAvailable -Name Hyper-V)
    $script:EffectItemNames = @('classic-menu', 'classic-menu-upgrade', 'classic-menu-nojournal', 'start-section', 'end-task', 'widgets', 'search-web', 'start-tips', 'menu-delay',
        'file-extensions', 'hidden-files', 'this-pc', 'taskbar-left', 'task-view', 'taskbar-search', 'session', 'two-accounts', 'rustdesk', 'netfx35')
}

BeforeAll {
    # Wyłącznik: żaden test na mockach nie może dotknąć prawdziwego Hyper-V (patrz Support\NoLiveVm.ps1).
    . (Join-Path $PSScriptRoot 'Support\NoLiveVm.ps1')
    Import-Module (Join-Path $PSScriptRoot '..\modules\VmCommon.psm1') -Force
    Import-Module (Join-Path $PSScriptRoot '..\modules\VmHost.psm1') -Force
    $script:EffectScriptPath = (Resolve-Path (Join-Path $PSScriptRoot '..\explore\Invoke-EffectCheck.ps1')).ProviderPath
    . $script:EffectScriptPath
    # Jak w prawdziwym przebiegu: skrypt włącza tryb ścisły.
    Set-StrictMode -Version Latest
    $script:AllItems = @('classic-menu', 'classic-menu-upgrade', 'classic-menu-nojournal', 'start-section', 'end-task', 'widgets', 'search-web', 'start-tips', 'menu-delay',
        'file-extensions', 'hidden-files', 'this-pc', 'taskbar-left', 'task-view', 'taskbar-search', 'session', 'two-accounts', 'rustdesk', 'netfx35')

    function script:Get-PlanText {
        param([string]$Item, [string]$Language = 'en')
        return @(Get-EffectPlan -Item $Item -Language $Language | ForEach-Object { Format-EffectStep -Step $_ })
    }

    function script:Get-PlanStep {
        param([string]$Item, [string]$Key)
        return @(Get-EffectPlan -Item $Item -Language 'en' | Where-Object { $_.Key -eq $Key })[0]
    }

    function script:New-GoodObservations {
        # Komplet obserwacji spełniający reguły pozycji: pierwsza dozwolona wartość każdego pola ('<any>' = dowolny tekst).
        param([string]$Item)
        $Out = [ordered]@{}
        $Rules = Get-EffectRules -Item $Item
        foreach ($Rule in $Rules.Keys) {
            $Step, $Field = $Rule -split '\.', 2
            if (-not $Out.Contains($Step)) { $Out[$Step] = @{} }
            $Value = @($Rules[$Rule])[0]
            $Out[$Step][$Field] = $(if ($Value -eq '<any>') { 'cokolwiek' } else { $Value })
        }
        return $Out
    }

    function script:New-CliResult {
        param([object]$Report, [int]$ExitCode = 0)
        return [pscustomobject]@{ ExitCode = $ExitCode; TimedOut = $false; Json = 'x'; ReportError = $null; Report = ($Report | ConvertTo-Json -Depth 6 | ConvertFrom-Json) }
    }

    # Linie odczytane z prawdziwych zrzutów z VM (rozpoznawanie tekstu na hoście, język polski).
    $script:StartRecent = @('Q bearch for apps, settings, and documents', 'Pinned', 'Microsoft Edge', 'Recent', 'Settings', 'Show all v', 'Audyt Tool A', 'Recently added', 'Ali', 'dso', 'View: Całegory')
    $script:StartHidden = @('Q bearch for apps, settings, and documents', 'Pinned', 'Microsoft Edge', 'Ali', 'Settings', 'Other', 'Show all v', 'dso', 'Accessibility')
    $script:StartProposed = @('Przypięte', 'Zegar', 'Pokaż mniej', 'Proponowane', 'Audyt Tool A', 'Ostatnio dodane', 'Wszystko', 'Wyświetl: Kategoria v')
    $script:StartHiddenPl = @('Przypięte', 'Pokaż wszystkie v', 'Wszystko', 'Inne', 'Ułatwienia dostępu', 'Wyświetl: Kategoria v')
}

Describe 'Plan elementów' {
    It 'zna dokładnie te elementy' {
        @(Get-EffectItemInfo | ForEach-Object { $_.Name }) | Should -Be $script:AllItems
    }
    It 'classic-menu: sonda, zmiana, restart, sonda, cofnięcie, restart, sonda' {
        Get-PlanText 'classic-menu' | Should -Be @('build new', 'before: probe ContextMenu FileMenu', 'apply: cli apply ux.classic-context-menu', 'restart: cli execute tools.restart-explorer',
            'after: probe ContextMenu FileMenu', 'undo: cli undo ux.classic-context-menu', 'restart-undo: cli execute tools.restart-explorer', 'undone: probe ContextMenu FileMenu')
    }
    It 'classic-menu-upgrade: poprzednie wydanie, podmiana, detect i undo; potem od nowa z ponownym apply' {
        Get-PlanText 'classic-menu-upgrade' | Should -Be @(
            'build previous', 'before: probe ContextMenu', 'a-apply: cli apply ux.classic-context-menu', 'build new', 'a-detect: cli detect ux.classic-context-menu', 'a-undo: cli undo ux.classic-context-menu', 'a-keys: menukeys',
            'build previous', 'b-apply: cli apply ux.classic-context-menu', 'build new', 'b-reapply: cli apply ux.classic-context-menu', 'restart: cli execute tools.restart-explorer',
            'after: probe ContextMenu FileMenu', 'b-undo: cli undo ux.classic-context-menu', 'b-keys: menukeys')
    }
    It 'classic-menu-nojournal: usunięcie historii przed cofnięciem' {
        Get-PlanText 'classic-menu-nojournal' | Should -Be @('build new', 'before: probe ContextMenu', 'apply: cli apply ux.classic-context-menu', 'journal: removejournal', 'undo: cli undo ux.classic-context-menu', 'keys: menukeys',
            'restart: cli execute tools.restart-explorer', 'after: probe ContextMenu FileMenu')
    }
    It '<Item>: sonda przed, po zmianie i po cofnięciu, zawsze po restarcie Eksploratora' -ForEach @(
        @{ Item = 'start-section'; Id = 'privacy.start-recommended-section'; Ops = 'Start'; First = @('content: probe StartContent') }
        @{ Item = 'end-task'; Id = 'ux.taskbar-end-task'; Ops = 'TaskbarMenu'; First = @() }
        @{ Item = 'widgets'; Id = 'privacy.widgets'; Ops = 'Taskbar'; First = @() }
    ) {
        Get-PlanText $Item | Should -Be (@('build new') + $First + @("before: probe $Ops", "apply: cli apply $Id", 'restart: cli execute tools.restart-explorer', "after: probe $Ops",
                "undo: cli undo $Id", 'restart-undo: cli execute tools.restart-explorer', "undone: probe $Ops"))
    }
    It '<Item>: sonda przed, zaraz po zmianie, po restarcie Eksploratora i po ponownym logowaniu' -ForEach @(
        @{ Item = 'search-web'; Id = 'privacy.search-web-results'; Ops = 'Search'; Network = $true }
        @{ Item = 'start-tips'; Id = 'privacy.start-recommendations'; Ops = 'Start'; Network = $true }
        @{ Item = 'menu-delay'; Id = 'ux.menu-delay'; Ops = 'MenuDelay'; Network = $false }
    ) {
        $Net = @(if ($Network) { 'network: network' })
        Get-PlanText $Item | Should -Be (@('build new') + $Net + @("before: probe $Ops", "apply: cli apply $Id", "after-apply: probe $Ops", 'restart: cli execute tools.restart-explorer', "after-restart: probe $Ops",
                'relogon: relogon', "after-relogon: probe $Ops"))
    }
    It '<Item>: zaraz po zmianie, po restarcie Eksploratora, po ponownym logowaniu i po cofnięciu' -ForEach @(
        @{ Item = 'file-extensions'; Id = 'ux.file-extensions'; Ops = 'Folder Desktop' }
        @{ Item = 'hidden-files'; Id = 'ux.hidden-files'; Ops = 'Folder Desktop' }
        @{ Item = 'this-pc'; Id = 'ux.explorer-this-pc'; Ops = 'ExplorerStart' }
        @{ Item = 'taskbar-left'; Id = 'ux.taskbar-left'; Ops = 'TaskbarIcon' }
        @{ Item = 'task-view'; Id = 'ux.taskbar-task-view'; Ops = 'TaskbarIcon' }
        @{ Item = 'taskbar-search'; Id = 'ux.taskbar-search'; Ops = 'TaskbarIcon' }
    ) {
        $Expected = @("before: probe $Ops", "apply: cli apply $Id", "after-apply: probe $Ops", 'restart: cli execute tools.restart-explorer', "after-restart: probe $Ops", 'relogon: relogon', "after-relogon: probe $Ops",
            "undo: cli undo $Id", "undone-now: probe $Ops", 'refresh-undo: cli execute tools.restart-explorer', "undone: probe $Ops")
        foreach ($Timing in 'Now', 'explorerRestart') { @(Get-EffectSwitchPlan -Item $Item -Timing $Timing | ForEach-Object { Format-EffectStep -Step $_ }) | Should -Be $Expected -Because $Timing }
        $Expected[9] = 'refresh-undo: relogon'
        @(Get-EffectSwitchPlan -Item $Item -Timing 'signIn' | ForEach-Object { Format-EffectStep -Step $_ }) | Should -Be $Expected
        (Get-PlanText $Item)[0] | Should -Be 'build new'
        @(Get-PlanText $Item).Count | Should -Be 12
    }
    It 'moment skutku przełączników pochodzi z pola effectAfter w ux.json' {
        $Ux = @([System.IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\..\..\src\DSOptimizer.Catalog\catalog\ux.json'), [System.Text.Encoding]::UTF8) | ConvertFrom-Json | ForEach-Object { $_ })
        foreach ($Entry in $Ux) {
            $Property = $Entry.PSObject.Properties['effectAfter']
            Get-EffectTiming -Id $Entry.id | Should -Be $(if ($Property) { $Property.Value } else { 'Now' }) -Because $Entry.id
        }
        Get-EffectTiming -Id 'ux.menu-delay' | Should -Be 'signIn'
        { Get-EffectTiming -Id 'ux.brak' } | Should -Throw '*ux.brak*'
    }
    It 'session, rustdesk, netfx35 i two-accounts' {
        Get-PlanText 'session' | Should -Be @('build new', 'disconnect: disconnect', 'install: cli list-install', 'apps: cli list-apps', 'autostart: cli list-autostart')
        Get-PlanText 'rustdesk' | Should -Be @('build new', 'network: network', 'first: cli install-apps install.rustdesk', 'service: service RustDesk', 'second: cli install-apps install.rustdesk')
        Get-PlanText 'netfx35' | Should -Be @('build new', 'network: network', 'first: cli execute tools.netfx35', 'value: netfx35', 'first-enable: dismenable', 'second: cli execute tools.netfx35', 'second-enable: dismenable', 'unknown: dismunknown')
        Get-PlanText 'two-accounts' | Should -Be @('build new', 'alone-list: othercli list-install', 'alone-install: othercli install-apps install.7zip', 'explorer: probe OtherExplorer',
            'both-list: othercli list-install', 'both-install: othercli install-apps install.7zip')
    }
    It 'fraza wyszukiwania zależy od języka VM' {
        @(Get-EffectPlan -Item 'search-web' -Language 'pl' | Where-Object { $_.Key -eq 'before' })[0].Ops[0].Query | Should -Be 'pogoda'
        @(Get-EffectPlan -Item 'search-web' -Language 'en' | Where-Object { $_.Key -eq 'before' })[0].Ops[0].Query | Should -Be 'weather'
    }
    It '<_>: każda reguła wskazuje krok z planu, a klucze kroków się nie powtarzają' -ForEach $script:EffectItemNames {
        $Keys = @(Get-EffectPlan -Item $_ -Language 'en' | Where-Object { $_.Do -ne 'build' } | ForEach-Object { $_.Key })
        @($Keys | Select-Object -Unique).Count | Should -Be $Keys.Count
        foreach ($Rule in (Get-EffectRules -Item $_).Keys) { $Keys | Should -Contain (($Rule -split '\.', 2)[0]) -Because $Rule }
    }
    It 'id pozycji z planu istnieją w katalogu programu (tools.netfx35 dochodzi osobną zmianą)' {
        $Catalog = @(Get-ChildItem (Join-Path $PSScriptRoot '..\..\..\src\DSOptimizer.Catalog\catalog') -Filter *.json | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) }) -join "`n"
        $Checked = 0
        foreach ($Name in $script:AllItems) {
            foreach ($Step in @(Get-EffectPlan -Item $Name -Language 'en' | Where-Object { $_.Do -eq 'cli' -and $_.ContainsKey('Id') -and $_.Id -ne 'tools.netfx35' })) {
                $Catalog | Should -Match ('"id": "' + [regex]::Escape($Step.Id) + '"')
                $Checked++
            }
        }
        $Checked | Should -BeGreaterThan 20
    }
}

Describe 'Werdykt z zapisanych obserwacji' {
    It '<_>: komplet dobrych obserwacji = Pass albo Recorded, także po zapisie i odczycie JSON' -ForEach $script:EffectItemNames {
        $Expected = if (@('classic-menu-nojournal', 'search-web', 'start-tips', 'menu-delay') -contains $_) { 'Recorded' } else { 'Pass' }
        $Good = New-GoodObservations -Item $_
        (Get-EffectVerdict -Item $_ -Observations $Good).Verdict | Should -Be $Expected
        (Get-EffectVerdict -Item $_ -Observations ($Good | ConvertTo-Json -Depth 8 | ConvertFrom-Json)).Verdict | Should -Be $Expected
    }
    It '<_>: brak dowolnej jednej obserwacji = Fail z nazwą pola, nigdy Pass ani Recorded' -ForEach $script:EffectItemNames {
        $Current = $_
        foreach ($Rule in (Get-EffectRules -Item $Current).Keys) {
            $Step, $Field = $Rule -split '\.', 2
            foreach ($Missing in 'pole', 'null', 'Unknown', 'krok') {
                $Obs = New-GoodObservations -Item $Current
                switch ($Missing) { 'pole' { $Obs[$Step].Remove($Field) } 'null' { $Obs[$Step][$Field] = $null } 'Unknown' { $Obs[$Step][$Field] = 'Unknown' } 'krok' { $Obs.Remove($Step) } }
                $Result = Get-EffectVerdict -Item $Current -Observations $Obs
                $Result.Verdict | Should -Be 'Fail' -Because "$Rule / $Missing"
                (@($Result.Reasons) -join ' ').Contains($Rule) | Should -BeTrue -Because $Rule
            }
        }
        (Get-EffectVerdict -Item $Current -Observations @{}).Verdict | Should -Be 'Fail'
        (Get-EffectVerdict -Item $Current -Observations $null).Verdict | Should -Be 'Fail'
    }
    It 'program zgłasza Applied, a menu dalej jest z Windows 11 = Fail (błąd z 4.0.8): <_>' -ForEach @('DesktopMenu', 'FileMenu') {
        $Obs = New-GoodObservations -Item 'classic-menu'
        $Obs['apply'].Outcome | Should -Be 'Applied'
        $Obs['after'][$_] = 'Modern'
        $Result = Get-EffectVerdict -Item 'classic-menu' -Observations $Obs
        $Result.Verdict | Should -Be 'Fail'
        @($Result.Reasons) | Should -Be @("after.${_}: jest 'Modern', oczekiwane 'Classic'")
    }
    It 'klasyczne menu już przed zmianą albo nadal po cofnięciu = Fail: <_>' -ForEach @('before', 'undone') {
        $Obs = New-GoodObservations -Item 'classic-menu'
        $Obs[$_].DesktopMenu = 'Classic'
        (Get-EffectVerdict -Item 'classic-menu' -Observations $Obs).Verdict | Should -Be 'Fail'
    }
    It 'aktualizacja z 4.0.8: detect inny niż Partial albo pozostały klucz = Fail' {
        foreach ($Change in @(@('a-detect', 'State', 'Applied'), @('a-keys', 'NewKey', 'Present'), @('b-keys', 'OldKey', 'Present'))) {
            $Obs = New-GoodObservations -Item 'classic-menu-upgrade'
            $Obs[$Change[0]][$Change[1]] = $Change[2]
            (Get-EffectVerdict -Item 'classic-menu-upgrade' -Observations $Obs).Verdict | Should -Be 'Fail' -Because ($Change -join ' ')
        }
    }
    It 'sekcji Start albo przycisku widżetów nie było przed zmianą = NotMeasured, choćby reszta wyglądała dobrze' -ForEach @(@{ Item = 'start-section'; Field = 'StartSection' }, @{ Item = 'widgets'; Field = 'Widgets' }) {
        $Obs = New-GoodObservations -Item $Item
        $Obs['before'][$Field] = 'Absent'
        $Result = Get-EffectVerdict -Item $Item -Observations $Obs
        $Result.Verdict | Should -Be 'NotMeasured'
        @($Result.Reasons) -join ' ' | Should -BeLike 'nie zmierzono*'
        # Przebieg kończy się na tej sondzie, więc dalszych kroków nie ma.
        (Get-EffectVerdict -Item $Item -Observations @{ before = @{ $Field = 'Absent' } }).Verdict | Should -Be 'NotMeasured'
    }
    It 'sekcja Start, która nie zniknęła albo nie wróciła = Fail' {
        $Obs = New-GoodObservations -Item 'start-section'; $Obs['after'].StartSection = 'Present'
        (Get-EffectVerdict -Item 'start-section' -Observations $Obs).Verdict | Should -Be 'Fail'
        $Obs = New-GoodObservations -Item 'start-section'; $Obs['undone'].StartSection = 'Absent'
        (Get-EffectVerdict -Item 'start-section' -Observations $Obs).Verdict | Should -Be 'Fail'
    }
    It 'zakres wyniku klasycznego menu: stare menu nie jest dowodem dla nowego' {
        foreach ($Item in 'classic-menu', 'classic-menu-upgrade', 'classic-menu-nojournal') {
            $Obs = New-GoodObservations -Item $Item
            $Obs['before'].MenuVersion = 'Old'
            (Get-EffectVerdict -Item $Item -Observations $Obs).Scope | Should -BeLike 'stare menu*nie jest dowodem dla nowego*' -Because $Item
            $Obs['before'].MenuVersion = 'New'
            (Get-EffectVerdict -Item $Item -Observations $Obs).Scope | Should -BeLike 'nowe menu*' -Because $Item
            $Obs['before'].Remove('MenuVersion')
            (Get-EffectVerdict -Item $Item -Observations $Obs).Scope | Should -BeLike 'nie rozpoznano*nie jest dowodem dla nowego*' -Because $Item
        }
        (Get-EffectVerdict -Item 'widgets' -Observations (New-GoodObservations -Item 'widgets')).Scope | Should -BeNullOrEmpty
    }
    It 'przełączniki: skutek nie później, niż obiecuje katalog, i trwały po zalogowaniu' {
        $Rules = Get-EffectSwitchRules -Item 'task-view' -Timing 'Now'
        $Rules['before.TaskView'] | Should -Be 'Present'
        foreach ($Step in 'after-apply', 'after-restart', 'after-relogon') { $Rules["$Step.TaskView"] | Should -Be 'Absent' -Because $Step }
        foreach ($Step in 'undone-now', 'undone') { $Rules["$Step.TaskView"] | Should -Be 'Present' -Because $Step }
        $Rules = Get-EffectSwitchRules -Item 'task-view' -Timing 'explorerRestart'
        $Rules['after-apply.TaskView'] | Should -Be '<any>'
        $Rules['after-restart.TaskView'] | Should -Be 'Absent'
        $Rules['undone-now.TaskView'] | Should -Be '<any>'
        $Rules['refresh-undo.Outcome'] | Should -Be 'Executed'
        $Rules = Get-EffectSwitchRules -Item 'task-view' -Timing 'signIn'
        $Rules['after-restart.TaskView'] | Should -Be '<any>'
        $Rules['after-relogon.TaskView'] | Should -Be 'Absent'
        $Rules['refresh-undo.NewSessionId'] | Should -Be '<any>'
        $Rules['undone.TaskView'] | Should -Be 'Present'
    }
    It 'przełączniki: odsłonięty chroniony plik systemowy = Fail na każdym kroku' -ForEach @('file-extensions', 'hidden-files') {
        foreach ($Step in 'before', 'after-apply', 'after-restart', 'after-relogon', 'undone-now', 'undone') {
            (Get-EffectSwitchRules -Item $_ -Timing 'signIn')["$Step.SystemFiles"] | Should -Not -Contain 'Shown'
        }
        $Obs = New-GoodObservations -Item $_
        $Obs['after-relogon'].SystemFiles = 'Shown'
        (Get-EffectVerdict -Item $_ -Observations $Obs).Verdict | Should -Be 'Fail'
    }
    It 'przełączniki: wartość wróciła po zalogowaniu albo cofnięcie nic nie dało = Fail; brak przycisku przed zmianą = NotMeasured' {
        $Obs = New-GoodObservations -Item 'taskbar-left'; $Obs['after-relogon'].StartSide = 'Center'
        (Get-EffectVerdict -Item 'taskbar-left' -Observations $Obs).Verdict | Should -Be 'Fail'
        $Obs = New-GoodObservations -Item 'this-pc'; $Obs['undone'].StartWinE = 'ThisPC'
        (Get-EffectVerdict -Item 'this-pc' -Observations $Obs).Verdict | Should -Be 'Fail'
        foreach ($Pair in @(@('task-view', 'TaskView'), @('taskbar-search', 'SearchBox'))) {
            (Get-EffectVerdict -Item $Pair[0] -Observations @{ before = @{ $Pair[1] = 'Absent' } }).Verdict | Should -Be 'NotMeasured' -Because $Pair[0]
        }
    }
    It 'session: niepewny użytkownik, inne konto albo sesja nadal na konsoli = Fail' {
        foreach ($Change in @(@('install', 'UserIsCertain', $false), @('apps', 'UserMatches', $false), @('disconnect', 'Disconnected', $false), @('install', 'WingetState', 'UserUncertain'), @('apps', 'UncertainApps', 25), @('autostart', 'CanToggle', $false))) {
            $Obs = New-GoodObservations -Item 'session'
            $Obs[$Change[0]][$Change[1]] = $Change[2]
            (Get-EffectVerdict -Item 'session' -Observations $Obs).Verdict | Should -Be 'Fail' -Because ($Change -join ' ')
        }
    }
    It 'two-accounts: pewność przy dwóch kontach albo wykonana instalacja = Fail' {
        foreach ($Change in @(@('both-list', 'UserIsCertain', $true), @('alone-list', 'UserMatches', $false), @('alone-install', 'ItemOutcome', 'Installed'), @('both-install', 'ItemOutcome', 'Installed'))) {
            $Obs = New-GoodObservations -Item 'two-accounts'
            $Obs[$Change[0]][$Change[1]] = $Change[2]
            (Get-EffectVerdict -Item 'two-accounts' -Observations $Obs).Verdict | Should -Be 'Fail' -Because ($Change -join ' ')
        }
    }
    It 'netfx35: drugie uruchomienie, które znowu włącza składnik = Fail' {
        $Obs = New-GoodObservations -Item 'netfx35'
        $Obs['second-enable'].Started = $true
        (Get-EffectVerdict -Item 'netfx35' -Observations $Obs).Verdict | Should -Be 'Fail'
    }
    It 'kod wyjścia: 0 tylko przy samych Pass, 2 przy zapisach i niezmierzonych bez błędu, 1 przy błędzie albo braku wyników' {
        $Pass = [pscustomobject]@{ Verdict = 'Pass' }; $Recorded = [pscustomobject]@{ Verdict = 'Recorded' }; $Fail = [pscustomobject]@{ Verdict = 'Fail' }; $None = [pscustomobject]@{ Verdict = 'NotMeasured' }
        Get-EffectExitCode -Results @($Pass, $Pass) | Should -Be 0
        Get-EffectExitCode -Results @($Pass, $Recorded) | Should -Be 2
        Get-EffectExitCode -Results @($Pass, $None) | Should -Be 2
        Get-EffectExitCode -Results @($Pass, $Recorded, $Fail) | Should -Be 1
        Get-EffectExitCode -Results @() | Should -Be 1
    }
}

Describe 'Stan ekranu z surowych odczytów' {
    It 'menu: klasa okna rozstrzyga, błąd i brak okna to Unknown' {
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'ContextMenu'; Classic = $true; Modern = $false; Error = $null }) | Should -Be 'Classic'
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'ContextMenu'; Classic = $false; Modern = $true; Error = $null }) | Should -Be 'Modern'
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'ContextMenu'; Classic = $false; Modern = $false; Error = $null }) | Should -Be 'Unknown'
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'ContextMenu'; Classic = $true; Modern = $true; Error = $null }) | Should -Be 'Unknown'
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'ContextMenu'; Classic = $true; Modern = $false; Error = 'x' }) | Should -Be 'Unknown'
        Get-EffectMenuState -Result $null | Should -Be 'Unknown'
    }
    It 'menu pliku liczy się tylko, gdy kliknięty był plik, a nie pulpit' {
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'FileMenu'; Classic = $true; Modern = $false; FileSelected = $true; Error = $null }) | Should -Be 'Classic'
        Get-EffectMenuState -Result ([pscustomobject]@{ Op = 'FileMenu'; Classic = $true; Modern = $false; FileSelected = $false; Error = $null }) | Should -Be 'Unknown'
    }
    It 'wersja menu Windows 11 z prawdziwych odczytów: nowe i stare' {
        Get-EffectMenuVersion -Lines @('View', 'App extensions', 'Customize menu') | Should -Be 'New'
        Get-EffectMenuVersion -Lines @('View', 'Open in Terminal', 'Show more options') | Should -Be 'Old'
        Get-EffectMenuVersion -Lines @('Widok', 'Otwórz w Terminalu', 'Pokaż więcej opcji') | Should -Be 'Old'
        Get-EffectMenuVersion -Lines @('Ask Copilot', 'Edit', 'Send to', 'Properties') | Should -Be 'Unknown'
        Get-EffectMenuVersion -Lines $null | Should -Be 'Unknown'
    }
    It 'sekcja menu Start z prawdziwych odczytów EN i PL, stara i nowa nazwa' {
        Get-EffectStartState -Lines $script:StartRecent | Should -Be 'Present'
        Get-EffectStartState -Lines $script:StartProposed | Should -Be 'Present'
        Get-EffectStartState -Lines $script:StartHidden | Should -Be 'Absent'
        Get-EffectStartState -Lines $script:StartHiddenPl | Should -Be 'Absent'
    }
    It 'zamknięte menu Start, nieczytelny zrzut i treść sekcji bez nagłówka to Unknown, nie „znikła”' {
        Get-EffectStartState -Lines @() | Should -Be 'Unknown'
        Get-EffectStartState -Lines $null | Should -Be 'Unknown'
        Get-EffectStartState -Lines @('Recycle Bin', 'Search') | Should -Be 'Unknown'
        Get-EffectStartState -Lines @('Pinned', 'Settings') | Should -Be 'Unknown'
        Get-EffectStartState -Lines @($script:StartRecent | Where-Object { $_ -ne 'Recent' }) | Should -Be 'Unknown'
        Get-EffectStartState -Lines @($script:StartHidden + 'DSO Skutek A') | Should -Be 'Unknown'
    }
    It 'widżety: brak przycisku liczy się tylko przy odczytanym pasku' {
        Get-EffectWidgetsState -Result ([pscustomobject]@{ Buttons = @('WidgetsButton | Widżety', 'StartButton | Start'); Error = $null }) | Should -Be 'Present'
        Get-EffectWidgetsState -Result ([pscustomobject]@{ Buttons = @('StartButton | Start'); Error = $null }) | Should -Be 'Absent'
        Get-EffectWidgetsState -Result ([pscustomobject]@{ Buttons = @(); Error = $null }) | Should -Be 'Unknown'
        Get-EffectWidgetsState -Result ([pscustomobject]@{ Buttons = @('StartButton | Start'); Error = 'x' }) | Should -Be 'Unknown'
    }
    It 'okno folderu: rozszerzenia, ukryty i chroniony plik systemowy z nazw; bez zwykłego pliku Unknown' {
        $Read = { param([string[]]$Names, $Problem) Get-EffectFileStates -Result ([pscustomobject]@{ Op = 'Folder'; Names = $Names; Error = $Problem }) }
        $States = & $Read @('zwykly')
        $States.Extensions | Should -Be 'Hidden'; $States.HiddenFiles | Should -Be 'Hidden'; $States.SystemFiles | Should -Be 'Hidden'
        $States = & $Read @('ukryty.txt', 'zwykly.txt')
        $States.Extensions | Should -Be 'Shown'; $States.HiddenFiles | Should -Be 'Shown'; $States.SystemFiles | Should -Be 'Hidden'
        (& $Read @('systemowy', 'ukryty', 'zwykly')).SystemFiles | Should -Be 'Shown'
        foreach ($States in (& $Read @()), (& $Read @('ukryty')), (& $Read @('zwykly') 'x'), (Get-EffectFileStates -Result $null)) { @($States.Values | Select-Object -Unique) | Should -Be @('Unknown') }
    }
    It 'start Eksploratora z ścieżki powłoki, nie z tytułu' {
        $Pc = '::{20D04FE0-3AEA-1069-A2D8-08002B30309D}'; $Main = '::{F874310E-B6B7-47DC-BC84-B9E6B38F5903}'
        Get-EffectStartFolder -Path @($Pc) | Should -Be 'ThisPC'
        Get-EffectStartFolder -Path @($Main, $Main) | Should -Be 'Home'
        Get-EffectStartFolder -Path @($Pc, $Main) | Should -Be 'Mixed'
        Get-EffectStartFolder -Path @('C:\dso-pliki') | Should -Be 'Unknown'
        Get-EffectStartFolder -Path @() | Should -Be 'Unknown'
        Get-EffectStartFolder -Path $null | Should -Be 'Unknown'
    }
    It 'pasek zadań z odczytów Pro i Home: strona przycisku Start, widok zadań, wyszukiwanie; bez Start Unknown' {
        $Bar = {
            param([string]$Field, [object[]]$Rows, $Problem)
            Get-EffectTaskbarIconState -Result ([pscustomobject]@{ Op = 'TaskbarIcon'; Field = $Field; TrayLeft = 0; Error = $Problem; Buttons = @($Rows | ForEach-Object { [pscustomobject]@{ Id = $_[0]; Left = $_[1]; Width = $_[2] } }) })
        }
        $Center = @(@('WidgetsButton', 6, 152), @('StartButton', 263, 45), @('SearchButton', 310, 220), @('TaskViewButton', 532, 44))
        $Crowded = @(@('WidgetsButton', 10, 44), @('StartButton', 223, 45), @('SearchButton', 268, 44), @('TaskViewButton', 312, 44))
        $Left = @(@('StartButton', 0, 55), @('Appid: MSEdge', 143, 44), @('WidgetsButton', 646, 152))
        & $Bar 'StartSide' $Center | Should -Be 'Center'
        & $Bar 'StartSide' $Crowded | Should -Be 'Center'
        & $Bar 'StartSide' $Left | Should -Be 'Left'
        & $Bar 'TaskView' $Center | Should -Be 'Present'
        & $Bar 'TaskView' $Left | Should -Be 'Absent'
        & $Bar 'SearchBox' $Center | Should -Be 'Present'
        & $Bar 'SearchBox' $Left | Should -Be 'Absent'
        & $Bar 'TaskView' @(, @('WidgetsButton', 6, 152)) | Should -Be 'Unknown'
        & $Bar 'SearchBox' $Left 'x' | Should -Be 'Unknown'
        & $Bar 'InnePole' $Left | Should -Be 'Unknown'
    }
    It 'wyniki sond przełączników trafiają do właściwych pól, a brak zrzutu pulpitu to Unknown' {
        $Pc = '::{20D04FE0-3AEA-1069-A2D8-08002B30309D}'
        $States = ConvertTo-EffectStates -Texts @{} -Results @(
            [pscustomobject]@{ Op = 'Folder'; Names = @('zwykly.txt'); Shot = 'f.png'; Error = $null }
            [pscustomobject]@{ Op = 'Desktop'; Shot = 'd.png'; Error = $null }
            [pscustomobject]@{ Op = 'TaskbarIcon'; Field = 'TaskView'; TrayLeft = 0; Buttons = @([pscustomobject]@{ Id = 'StartButton'; Left = 0; Width = 55 }); Shot = 't.png'; Error = $null }
            [pscustomobject]@{ Op = 'ExplorerStart'; WinE = @($Pc); Tab = @($Pc, $Pc); Icon = @($Pc); Shot = 'e.png'; Error = $null })
        $States.Extensions | Should -Be 'Shown'
        $States.DesktopShot | Should -Be 'd.png'
        $States.TaskView | Should -Be 'Absent'
        foreach ($Field in 'StartWinE', 'StartTab', 'StartIcon') { $States[$Field] | Should -Be 'ThisPC' -Because $Field }
        $States = ConvertTo-EffectStates -Texts @{} -Results @([pscustomobject]@{ Op = 'Desktop'; Shot = $null; Error = $null }, [pscustomobject]@{ Op = 'ExplorerStart'; WinE = @($Pc); Tab = @(); Icon = @(); Shot = $null; Error = 'x' })
        foreach ($Field in 'DesktopShot', 'StartWinE', 'StartTab', 'StartIcon') { $States[$Field] | Should -Be 'Unknown' -Because $Field }
    }
    It 'Ctrl+T bez nowej karty (mniej niż dwie ścieżki) to Unknown, nie start z pierwszego okna' {
        $Pc = '::{20D04FE0-3AEA-1069-A2D8-08002B30309D}'
        foreach ($Tab in @(, @($Pc)), @(, @())) {
            $States = ConvertTo-EffectStates -Texts @{} -Results @([pscustomobject]@{ Op = 'ExplorerStart'; WinE = @($Pc); Tab = $Tab[0]; Icon = @($Pc); Shot = 'e.png'; Error = $null })
            $States.StartTab | Should -Be 'Unknown' -Because "ścieżek: $(@($Tab[0]).Count)"
            $States.StartWinE | Should -Be 'ThisPC'
            $States.StartIcon | Should -Be 'ThisPC'
        }
    }
    It '„Zakończ zadanie”: z drzewa okien albo ze zrzutu; bez odczytanego menu Unknown' {
        $Items = @('ListItem | Ustawienia', 'ListItem | Zakończ zadanie', 'ListItem | Zamknij okno')
        Get-EffectEndTaskState -Result ([pscustomobject]@{ MenuItems = $Items; Error = $null }) -Lines @() | Should -Be 'Present'
        Get-EffectEndTaskState -Result ([pscustomobject]@{ MenuItems = @('ListItem | Settings', 'ListItem | Close window'); Error = $null }) -Lines @() | Should -Be 'Absent'
        Get-EffectEndTaskState -Result ([pscustomobject]@{ MenuItems = @(); Error = $null }) -Lines @('Pin to taskbar', 'End łask', 'Close window') | Should -Be 'Present'
        Get-EffectEndTaskState -Result ([pscustomobject]@{ MenuItems = @(); Error = $null }) -Lines @('Search') | Should -Be 'Unknown'
        Get-EffectEndTaskState -Result ([pscustomobject]@{ MenuItems = $Items; Error = 'x' }) -Lines @() | Should -Be 'Unknown'
    }
    It 'raport CLI: wynik, użytkownik, winget, pozycje; braki to $null, nie wartość domyślna' {
        $Sid = 'S-1-5-21-1-2-3-1000'
        $Install = ConvertTo-EffectCliObservation -UserSid $Sid -Result (New-CliResult -ExitCode 1 -Report @{ product = 'DSOptimizer 4.0.9'; outcome = $null; user = @{ sid = $Sid; isCertain = $false }; winget = @{ state = 'UserUncertain' }; installItems = @(@{ id = 'install.7zip'; outcome = 'Refused'; message = 'm' }) })
        $Install.ExitCode | Should -Be 1
        $Install.UserMatches | Should -BeTrue
        $Install.UserIsCertain | Should -BeFalse
        $Install.WingetState | Should -Be 'UserUncertain'
        $Install.ItemOutcome | Should -Be 'Refused'
        $Install.UncertainApps | Should -BeNullOrEmpty
        $Install.Outcome | Should -BeNullOrEmpty
        $Apps = ConvertTo-EffectCliObservation -UserSid $Sid -Result (New-CliResult -Report @{ user = @{ sid = 'S-1-5-21-9'; isCertain = $true }; apps = @(@{ id = 'a'; removability = 'Removable' }, @{ id = 'b'; removability = 'UserUncertain' }) })
        $Apps.UserMatches | Should -BeFalse
        $Apps.HasApps | Should -BeTrue
        $Apps.UncertainApps | Should -Be 1
        $Auto = ConvertTo-EffectCliObservation -UserSid $Sid -Result (New-CliResult -Report @{ user = @{ sid = $Sid; isCertain = $true }; autostartRows = @(@{ id = 'x'; canToggle = $false }, @{ id = 'y'; canToggle = $true }) })
        $Auto.CanToggle | Should -BeTrue
        (ConvertTo-EffectCliObservation -UserSid $Sid -Result (New-CliResult -Report @{ installItems = @() })).ItemOutcome | Should -BeNullOrEmpty
        $None = ConvertTo-EffectCliObservation -UserSid $Sid -Result ([pscustomobject]@{ ExitCode = -1; TimedOut = $true; Json = $null; Report = $null; ReportError = $null })
        $None.TimedOut | Should -BeTrue
        foreach ($Field in 'Outcome', 'State', 'UserIsCertain', 'UserMatches', 'WingetState', 'ItemOutcome', 'CanToggle') { $None.$Field | Should -BeNullOrEmpty -Because $Field }
    }
}

Describe 'Odczyt tekstu ze zrzutu na hoście' {
    It 'czyta nagłówki z obrazu wielkości ekranu VM' {
        if (-not (Test-EffectOcr)) { Set-ItResult -Skipped -Because 'ten Windows nie ma rozpoznawania tekstu dla języka użytkownika'; return }
        Add-Type -AssemblyName System.Drawing
        $Path = Join-Path $TestDrive 'start.png'
        $Bitmap = New-Object System.Drawing.Bitmap(1024, 768)
        $Graphics = [System.Drawing.Graphics]::FromImage($Bitmap)
        $Font = New-Object System.Drawing.Font('Segoe UI', 10, [System.Drawing.FontStyle]::Bold)
        try {
            $Graphics.Clear([System.Drawing.Color]::WhiteSmoke)
            $Graphics.DrawString('Pinned', $Font, [System.Drawing.Brushes]::Black, 255, 144)
            $Graphics.DrawString('Recent', $Font, [System.Drawing.Brushes]::Black, 255, 384)
            $Bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $Font.Dispose(); $Graphics.Dispose(); $Bitmap.Dispose() }
        $Lines = @(Get-EffectScreenText -Path $Path)
        $Lines | Should -Contain 'Pinned'
        $Lines | Should -Contain 'Recent'
    }
    It 'brak pliku = wyjątek, nie pusta lista' {
        { Get-EffectScreenText -Path (Join-Path $TestDrive 'brak.png') } | Should -Throw
    }
}

Describe 'Kod wysyłany do VM' {
    BeforeAll {
        $script:SessionText = Get-EffectSessionScript
        $script:GuestText = Get-EffectGuestScript
        function script:Get-ParsedScript {
            param([string]$Text)
            $Tokens = $null; $Errors = $null
            $Ast = [System.Management.Automation.Language.Parser]::ParseInput($Text, [ref]$Tokens, [ref]$Errors)
            if (@($Errors).Count -gt 0) { throw (@($Errors | ForEach-Object { $_.Message }) -join '; ') }
            return $Ast
        }
        function script:Get-MissingCommands {
            # Polecenia użyte w tekście, których nie ma ani w nim samym, ani w czystym Windows PowerShell (funkcje tego procesu się nie liczą).
            param($Ast)
            $Defined = @($Ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] }, $true) | ForEach-Object { $_.Name })
            $Used = @($Ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.CommandAst] }, $true) | ForEach-Object { $_.GetCommandName() } | Where-Object { $_ } | Select-Object -Unique)
            return @($Used | Where-Object {
                    if ($Defined -contains $_) { return $false }
                    $Command = Get-Command -Name $_ -ErrorAction SilentlyContinue | Select-Object -First 1
                    if ($null -eq $Command) { return $true }
                    return (-not $Command.Source -or $Command.Source -match '^(Vm|Explore)')
                })
        }
    }
    It 'skrypt sesji i funkcje gościa parsują się i nie wołają niczego spoza siebie' {
        Get-MissingCommands -Ast (Get-ParsedScript $script:SessionText) | Should -BeNullOrEmpty
        Get-MissingCommands -Ast (Get-ParsedScript $script:GuestText) | Should -BeNullOrEmpty
    }
    It 'sondy okien pochodzą z Invoke-E4A1Exploration.ps1 bez zmian' {
        $Source = [System.IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\explore\Invoke-E4A1Exploration.ps1'), [System.Text.Encoding]::UTF8).Replace("`r`n", "`n")
        $Own = [System.IO.File]::ReadAllText($script:EffectScriptPath, [System.Text.Encoding]::UTF8)
        $Ast = Get-ParsedScript $script:SessionText
        foreach ($Name in 'Get-E4A1K2ContextMenu', 'Get-E4A1K2Start', 'Get-E4A1K2Taskbar', 'Get-E4A1K2TaskbarMenu', 'Get-E4A1K2Search') {
            $Function = $Ast.Find({ param($n) $n -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $n.Name -eq $Name }, $true)
            $Text = $Function.Body.Extent.Text
            $Body = $Text.Substring(1, $Text.Length - 2).Trim().Replace("`r`n", "`n")
            $Source.Contains($Body) | Should -BeTrue -Because $Name
            $Own | Should -Not -Match "function $Name" -Because 'bez kopiowania'
        }
    }
    It 'wczytanie sond nie podmienia parametrów tego skryptu' {
        # Skrypt E4A1 ma własne $VmName, $CheckpointName, $OutDirectory i $ShowPlan; dot-sourcing w zasięgu skryptu zmieniłby wybraną VM.
        $Build = Join-Path $TestDrive 'kopia'
        $null = New-Item -ItemType Directory -Path $Build -Force
        Set-Content -LiteralPath (Join-Path $Build 'DSOptimizer.exe') -Value 'x'
        $Out = Join-Path ([System.IO.Path]::GetTempPath()) "dso-effect-plan-$([guid]::NewGuid().ToString('N'))"
        $Text = & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -Command "[Console]::OutputEncoding=[Text.Encoding]::UTF8; & '$($script:EffectScriptPath)' -VmName DSO-EN-Pro -CheckpointName aktualna-x -BuildDirectory '$Build' -OutDirectory '$Out' -Item classic-menu -ShowPlan; exit `$LASTEXITCODE"
        $LASTEXITCODE | Should -Be 0 -Because ($Text -join "`n")
        $Shown = ($Text -join "`n") | ConvertFrom-Json
        $Shown.VmName | Should -Be 'DSO-EN-Pro'
        $Shown.CheckpointName | Should -Be 'aktualna-x'
        $Shown.OutDirectory | Should -Be $Out
        @($Shown.Items).Count | Should -Be 1
        $Shown.Items[0].Steps | Should -Contain 'before: probe ContextMenu FileMenu'
        Test-Path -LiteralPath $Out | Should -BeFalse
    }
    It 'kod C# sond kompiluje się w Windows PowerShell (bez uruchamiania)' {
        { Initialize-EffectDesktop } | Should -Not -Throw
        { Initialize-EffectMenu } | Should -Not -Throw
        { Initialize-EffectSession } | Should -Not -Throw
        'DsoEffectDesktop' -as [type] | Should -Not -BeNullOrEmpty
        'DsoEffectMenu' -as [type] | Should -Not -BeNullOrEmpty
        'DsoEffectSession' -as [type] | Should -Not -BeNullOrEmpty
    }
    It 'pierwsza instrukcja to bezpiecznik: <_>' -ForEach @('Invoke-EffectOps', 'Remove-EffectJournal', 'Invoke-EffectRelogon', 'Invoke-EffectDisconnect', 'New-EffectStartContent', 'Get-EffectFileMenu', 'Get-EffectMenuDelay',
        'Close-EffectFolders', 'Get-EffectFolderPath', 'New-EffectFiles', 'Get-EffectFolder', 'Get-EffectDesktop', 'Get-EffectTaskbarIcon', 'Get-EffectExplorerStart', 'Start-EffectOtherExplorer', 'Invoke-EffectOtherCli', 'Get-EffectUnknownFeature') {
        # Sprawdzamy kod, bo wywołania na hoście nie ryzykujemy.
        (Get-Command $_ -CommandType Function).ScriptBlock.Ast.Body.EndBlock.Statements[0].Extent.Text | Should -Be 'Assert-EffectInsideVm'
    }
    It 'bezpiecznik: host i tryb mocków = odmowa, VM DSO = zgoda' {
        { Assert-EffectInsideVm -ComputerName 'DSO-EN-PRO' } | Should -Throw '*DSO_VM_TESTS_MOCK_ONLY*'
        $Saved = $env:DSO_VM_TESTS_MOCK_ONLY
        try {
            [Environment]::SetEnvironmentVariable('DSO_VM_TESTS_MOCK_ONLY', $null)
            { Assert-EffectInsideVm } | Should -Throw '*tylko w VM DSO*'
            foreach ($Name in (Get-DsoVmDefinitions).ComputerName) { { Assert-EffectInsideVm -ComputerName $Name } | Should -Not -Throw }
        }
        finally { $env:DSO_VM_TESTS_MOCK_ONLY = $Saved }
    }
}

Describe 'Wybór elementów i katalogów' {
    It 'bez -Item: wszystko, co ma sens na tej edycji' {
        @(Resolve-EffectItems -Item @() -VmName 'DSO-EN-Pro' -PreviousBuildDirectory 'C:\x') | Should -Be $script:AllItems
        $OnHome = @(Resolve-EffectItems -Item @() -VmName 'DSO-PL-Home' -PreviousBuildDirectory 'C:\x')
        $OnHome | Should -Be @($script:AllItems | Where-Object { $_ -ne 'session' })
    }
    It 'lista z przecinkiem w jednym napisie, bez powtórzeń, w stałej kolejności' {
        @(Resolve-EffectItems -Item @('widgets,classic-menu', 'widgets') -VmName 'DSO-EN-Pro') | Should -Be @('classic-menu', 'widgets')
    }
    It 'nieznany element, session na Home i brak poprzedniego wydania = odmowa przed ruszeniem VM' {
        { Resolve-EffectItems -Item @('brak') -VmName 'DSO-EN-Pro' } | Should -Throw '*brak*'
        { Resolve-EffectItems -Item @('session') -VmName 'DSO-EN-Home' } | Should -Throw '*Pro*'
        { Resolve-EffectItems -Item @('classic-menu-upgrade') -VmName 'DSO-EN-Pro' } | Should -Throw '*PreviousBuildDirectory*'
    }
    It 'katalog buildu: kopia poza repo, także rozpakowany zip z podkatalogiem DSOptimizer' {
        $Flat = Join-Path $TestDrive 'flat'; $Zip = Join-Path $TestDrive 'zip'
        foreach ($Directory in $Flat, (Join-Path $Zip 'DSOptimizer')) { $null = New-Item -ItemType Directory -Path $Directory -Force; Set-Content -LiteralPath (Join-Path $Directory 'DSOptimizer.exe') -Value 'x' }
        Resolve-EffectBuildDirectory -Path $Flat -RepoRoot 'C:\repo' | Should -Be $Flat
        Resolve-EffectBuildDirectory -Path $Zip -RepoRoot 'C:\repo' | Should -Be (Join-Path $Zip 'DSOptimizer')
        { Resolve-EffectBuildDirectory -Path (Join-Path $TestDrive 'nic') -RepoRoot 'C:\repo' } | Should -Throw '*DSOptimizer.exe*'
        { Resolve-EffectBuildDirectory -Path $Flat -RepoRoot (Split-Path -Parent $Flat) } | Should -Throw '*kopi*'
    }
}

Describe 'Przebieg jednego elementu na mockach' -Skip:(-not $script:HasHyperV) {
    BeforeEach {
        $script:Calls = [System.Collections.Generic.List[string]]::new()
        $script:VmState = 'Off'
        $script:Cleanup = [pscustomobject]@{ Ok = $true; Problems = @() }
        Mock Assert-DsoVmLiveAllowed { }
        Mock Get-VM { [pscustomobject]@{ State = $script:VmState } }
        Mock Get-VMSnapshot { @([pscustomobject]@{ Name = 'czysta-26H2' }, [pscustomobject]@{ Name = 'aktualna-x' }) }
        Mock Get-DsoVmCredential { [pscredential]::new('Administrator', (ConvertTo-SecureString 'Test-Haslo-1!' -AsPlainText -Force)) }
        Mock Restore-VmCleanState { $script:Calls.Add("restore $CheckpointName") }
        Mock Start-VM { $script:Calls.Add('start') }
        Mock Wait-VmReady { $null }
        Mock Connect-VMNetworkAdapter { $script:Calls.Add("connect $SwitchName") }
        Mock Copy-DsoBuildToVm -RemoveParameterValidation 'Session' -MockWith { $script:Calls.Add("copy $BuildDirectory") }
        Mock Start-Sleep { }
        Mock Write-Host { }
        Mock Complete-ExploreVmCleanup { $script:Calls.Add("cleanup $CheckpointName"); $script:Cleanup }
        Mock Invoke-EffectGuest { $script:Calls.Add("guest $Name"); [pscustomobject]@{ UserSid = 'S-1-5-21-1-2-3-1000'; Build = '26300.1'; Connected = $true } }
        Mock Invoke-EffectCli {
            $script:Calls.Add("cli $($Step.Command)")
            $Outcome = switch ($Step.Command) { 'apply' { 'Applied' } 'undo' { 'Undone' } 'execute' { 'Executed' } default { $null } }
            [pscustomobject]@{ Outcome = $Outcome }
        }
        $script:MenuAfter = 'Classic'
        $script:Section = 'Absent'
        Mock Invoke-EffectProbe { $script:Calls.Add("probe $($Step.Key)"); $Menu = if ($Step.Key -eq 'after') { $script:MenuAfter } else { 'Modern' }; [pscustomobject]@{ DesktopMenu = $Menu; FileMenu = $Menu; MenuVersion = 'Old'; StartSection = $script:Section } }
        $script:Run = @{ VmName = 'DSO-EN-Pro'; CheckpointName = 'aktualna-x'; BuildDirectory = 'C:\nowy'; PreviousBuildDirectory = 'C:\stary'; OutDirectory = (Join-Path $TestDrive "wyniki-$([guid]::NewGuid().ToString('N'))"); ReadyTimeoutSeconds = 60 }
    }
    It 'od checkpointu do sprzątania; wynik Pass z zapisaną wersją menu' {
        $Result = Invoke-EffectItem -Item 'classic-menu' @script:Run
        $Result.Verdict | Should -Be 'Pass' -Because (@($Result.Reasons) + $Result.Error -join '; ')
        $Result.Scope | Should -BeLike 'stare menu*'
        $script:Calls[0..1] | Should -Be @('restore aktualna-x', 'start')
        $script:Calls[-1] | Should -Be 'cleanup czysta-26H2'
        $script:Calls | Should -Contain 'copy C:\nowy'
        $script:Calls | Should -Not -Contain 'connect Default Switch'
    }
    It 'menu Windows 11 mimo „Applied” = Fail' {
        $script:MenuAfter = 'Modern'
        (Invoke-EffectItem -Item 'classic-menu' @script:Run).Verdict | Should -Be 'Fail'
    }
    It 'brak sekcji Start na początku: NotMeasured i żadnej zmiany w programie' {
        $Result = Invoke-EffectItem -Item 'start-section' @script:Run
        $Result.Verdict | Should -Be 'NotMeasured'
        @($script:Calls | Where-Object { $_ -like 'cli *' }).Count | Should -Be 0
        $script:Calls[-1] | Should -Be 'cleanup czysta-26H2'
    }
    It 'wyjątek w połowie: Fail z przyczyną, zebrane obserwacje zostają, revert i odłączenie karty w finally' {
        Mock Invoke-EffectCli { throw 'awaria kroku' }
        $Result = Invoke-EffectItem -Item 'classic-menu' @script:Run
        $Result.Verdict | Should -Be 'Fail'
        $Result.Error | Should -BeLike '*apply*awaria kroku*'
        $Result.Observations['before'].DesktopMenu | Should -Be 'Modern'
        $script:Calls[-1] | Should -Be 'cleanup czysta-26H2'
        $Result.Stop | Should -BeFalse
    }
    It 'nieudane sprzątanie = Fail i stop dalszych elementów, choć obserwacje były dobre' {
        $script:Cleanup = [pscustomobject]@{ Ok = $false; Problems = @('karta podłączona') }
        $Result = Invoke-EffectItem -Item 'classic-menu' @script:Run
        $Result.Verdict | Should -Be 'Fail'
        $Result.Stop | Should -BeTrue
        $Result.Error | Should -BeLike '*karta podłączona*'
    }
    It 'błąd logowania = stop (blokada konta), ze sprzątaniem' {
        Mock Wait-VmReady { $E = [System.InvalidOperationException]::new('złe hasło'); $E.Data['VmAuthFailure'] = $true; throw $E }
        $Result = Invoke-EffectItem -Item 'classic-menu' @script:Run
        $Result.Stop | Should -BeTrue
        $script:Calls[-1] | Should -Be 'cleanup czysta-26H2'
    }
    It 'VM zajęta albo bez checkpointu: odmowa bez revertu i bez sprzątania cudzego przebiegu' {
        $script:VmState = 'Running'
        { Invoke-EffectItem -Item 'classic-menu' @script:Run } | Should -Throw '*Off*'
        $script:VmState = 'Off'
        $script:Run.CheckpointName = 'inna'
        { Invoke-EffectItem -Item 'classic-menu' @script:Run } | Should -Throw '*inna*'
        $script:Calls.Count | Should -Be 0
    }
    It 'element z siecią podłącza kartę dopiero po starcie; aktualizacja podmienia build' {
        $null = Invoke-EffectItem -Item 'rustdesk' @script:Run
        $script:Calls.IndexOf('connect Default Switch') | Should -BeGreaterThan $script:Calls.IndexOf('start')
        $script:Calls.Clear()
        $null = Invoke-EffectItem -Item 'classic-menu-upgrade' @script:Run
        @($script:Calls | Where-Object { $_ -like 'copy *' }) | Should -Be @('copy C:\stary', 'copy C:\nowy', 'copy C:\stary', 'copy C:\nowy')
    }
    It 'seria: zapis effect.json, stop po nieudanym sprzątaniu, reszta jako nieuruchomiona, bez nadpisania starego wyniku' {
        $script:Cleanup = [pscustomobject]@{ Ok = $false; Problems = @('p') }
        $Outcome = Invoke-EffectCheck -Items @('classic-menu', 'widgets') -Arguments $script:Run
        @($Outcome.Results | ForEach-Object { $_.Verdict }) | Should -Be @('Fail', 'Fail')
        $Outcome.Results[1].Error | Should -BeLike '*nie uruchomiono*'
        $Outcome.Path | Should -Be (Join-Path $script:Run.OutDirectory 'DSO-EN-Pro\effect.json')
        $Saved = Get-Content -LiteralPath $Outcome.Path -Raw -Encoding UTF8 | ConvertFrom-Json
        @($Saved.items | ForEach-Object { $_.Item }) | Should -Be @('classic-menu', 'widgets')
        $Saved.items[0].Observations.before.DesktopMenu | Should -Be 'Modern'
        (Get-Content -LiteralPath $Outcome.Path -Raw) | Should -Not -Match 'Test-Haslo'
        { Invoke-EffectCheck -Items @('widgets') -Arguments $script:Run } | Should -Throw '*już istnieje*'
    }
}

Describe 'Sonda: ponawianie i zrzuty' {
    BeforeEach {
        $script:Texts = [System.Collections.Generic.Queue[object]]::new()
        Mock Start-Sleep { }
        Mock Invoke-EffectSession { @([pscustomobject]@{ Op = 'Start'; Shot = 'a.png'; Error = $null }) }
        Mock Copy-EffectShots { }
        Mock Get-EffectScreenText { $script:Texts.Dequeue() }
        $script:Context = @{ Item = 'start-section'; ShotDirectory = $TestDrive }
    }
    It 'przed zmianą czeka na sekcję, która pojawia się z opóźnieniem, i zapisuje każdą próbę' {
        $script:Texts.Enqueue($script:StartHidden); $script:Texts.Enqueue($script:StartRecent)
        $Out = Invoke-EffectProbe -Context $script:Context -Step (Get-PlanStep 'start-section' 'before')
        $Out.StartSection | Should -Be 'Present'
        @($Out.Attempts).Count | Should -Be 2
    }
    It 'po zmianie nie czeka, aż sekcja zniknie: pierwszy czytelny odczyt rozstrzyga' {
        $script:Texts.Enqueue($script:StartRecent); $script:Texts.Enqueue($script:StartHidden)
        (Invoke-EffectProbe -Context $script:Context -Step (Get-PlanStep 'start-section' 'after')).StartSection | Should -Be 'Present'
    }
    It 'nieczytelne próby kończą się Unknown po limicie' {
        1..10 | ForEach-Object { $script:Texts.Enqueue(@('Search')) }
        $Out = Invoke-EffectProbe -Context $script:Context -Step (Get-PlanStep 'start-section' 'after')
        $Out.StartSection | Should -Be 'Unknown'
        @($Out.Attempts).Count | Should -Be 4
    }
    It 'zapisuje wersję menu, która była na ekranie' {
        Mock Invoke-EffectSession { @([pscustomobject]@{ Op = 'ContextMenu'; Classic = $false; Modern = $true; Shot = 'b.png'; Error = $null }) }
        $script:Texts.Enqueue(@('View', 'Show more options'))
        $Out = Invoke-EffectProbe -Context $script:Context -Step (Get-PlanStep 'classic-menu-upgrade' 'before')
        $Out.DesktopMenu | Should -Be 'Modern'
        $Out.MenuVersion | Should -Be 'Old'
    }
}

Describe 'Wywołania programu i drugiego konta' {
    It 'argumenty CLI: zmiana bez punktu przywracania, instalacja przez AppIds, listy bez id' {
        @(Get-EffectCliArguments -Step @{ Command = 'apply'; Id = 'ux.menu-delay' } -OutPath 'C:\dso\out\a.json') | Should -Be @('--apply', 'ux.menu-delay', '--out', 'C:\dso\out\a.json', '--restore-point', 'skip')
        @(Get-EffectCliArguments -Step @{ Command = 'install-apps'; Id = 'install.rustdesk' } -OutPath 'C:\dso\out\a.json') | Should -Be @('--install-apps', 'install.rustdesk', '--out', 'C:\dso\out\a.json')
        @(Get-EffectCliArguments -Step @{ Command = 'list-apps' } -OutPath 'C:\dso\out\a.json') | Should -Be @('--list-apps', '--out', 'C:\dso\out\a.json')
    }
    It 'hasło drugiego konta idzie tylko do operacji, które go potrzebują, i nie zostaje w planie' {
        Mock Invoke-DsoUserSessionScript -RemoveParameterValidation 'Session' -MockWith { $script:Sent = @($DataFiles.Values)[0]; '{"Ok":true,"Error":null,"Results":[{"Op":"Start"}]}' }
        $Context = @{ Session = $null; Layout = (Get-DsoVmLayout); SessionScript = 'x'; Credential = [pscredential]::new('Administrator', (ConvertTo-SecureString 'Test-Haslo-1!' -AsPlainText -Force)) }
        $Ops = @(@{ Op = 'OtherExplorer' }, @{ Op = 'Start'; Label = 'a' })
        @(Invoke-EffectSession -Context $Context -Name 'explorer-1' -Ops $Ops).Count | Should -Be 1
        $Parsed = $script:Sent | ConvertFrom-Json
        $Parsed[0].UserName | Should -Be 'Administrator'
        $Parsed[0].Password | Should -Be 'Test-Haslo-1!'
        $Parsed[1].PSObject.Properties['Password'] | Should -BeNullOrEmpty
        $Ops[0].ContainsKey('Password') | Should -BeFalse
    }
    It 'błąd całej sondy w VM = wyjątek, nie pusta obserwacja' {
        Mock Invoke-DsoUserSessionScript -RemoveParameterValidation 'Session' -MockWith { '{"Ok":false,"Error":"awaria","Results":[]}' }
        { Invoke-EffectSession -Context @{ Session = $null; Layout = (Get-DsoVmLayout); SessionScript = 'x'; Credential = $null } -Name 'a' -Ops @(@{ Op = 'Start' }) } | Should -Throw '*awaria*'
    }
}

Describe 'Plik skryptu' {
    It 'UTF-8 z BOM: <_>' -ForEach @('..\explore\Invoke-EffectCheck.ps1', 'EffectCheck.Tests.ps1') {
        (Get-Content -LiteralPath (Join-Path $PSScriptRoot $_) -Encoding Byte -TotalCount 3) -join ',' | Should -Be '239,187,191'
    }
}

AfterAll { Clear-NoLiveVm }
