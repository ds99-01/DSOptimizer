BeforeDiscovery {
    $Advanced = 'Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced'
    $script:SwitchCases = @(
        @{ Case = 'ux-file-extensions'; Id = 'ux.file-extensions'; Key = $Advanced; Value = 'HideFileExt'; Target = 0 }
        @{ Case = 'ux-hidden-files'; Id = 'ux.hidden-files'; Key = $Advanced; Value = 'Hidden'; Target = 1 }
        @{ Case = 'ux-explorer-this-pc'; Id = 'ux.explorer-this-pc'; Key = $Advanced; Value = 'LaunchTo'; Target = 1 }
        @{ Case = 'ux-taskbar-left'; Id = 'ux.taskbar-left'; Key = $Advanced; Value = 'TaskbarAl'; Target = 0 }
        @{ Case = 'ux-taskbar-task-view'; Id = 'ux.taskbar-task-view'; Key = $Advanced; Value = 'ShowTaskViewButton'; Target = 0 }
        @{ Case = 'ux-taskbar-search'; Id = 'ux.taskbar-search'; Key = 'Software\Microsoft\Windows\CurrentVersion\Search'; Value = 'SearchboxTaskbarMode'; Target = 0 }
    )
}

BeforeAll {
    # Wyłącznik: żaden test na mockach nie może dotknąć prawdziwego Hyper-V (patrz Support\NoLiveVm.ps1).
    . (Join-Path $PSScriptRoot 'Support\NoLiveVm.ps1')
    Import-Module (Join-Path $PSScriptRoot '..\modules\VmCommon.psm1') -Force
    Import-Module (Join-Path $PSScriptRoot '..\modules\VmRun.psm1') -Force
    $VmRoot = Join-Path $PSScriptRoot '..'
    $script:Cases = Import-VmCases -CasesPath (Join-Path $VmRoot 'cases.psd1') -CatalogPath (Join-Path $VmRoot 'catalog\vm-test-catalog.json')
    $UxPath = Join-Path $VmRoot '..\..\src\DSOptimizer.Catalog\catalog\ux.json'
    $script:Ux = @([System.IO.File]::ReadAllText($UxPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json | ForEach-Object { $_ })
}

Describe 'Przypadki przełączników Eksploratora i paska' {
    It '<Case>: pełny przebieg na jednej wartości zalogowanego użytkownika, klucz zostaje, konto administratora bez zmian' -ForEach $script:SwitchCases {
        $Item = @($script:Cases | Where-Object Name -EQ $Case)
        $Item.Count | Should -Be 1
        $Item[0].TweakId | Should -Be $Id
        $Item[0].Flow | Should -Be 'Full'
        $Item[0].Catalog | Should -Be 'BuiltIn'
        @($Item[0].Snapshot.Registry).Count | Should -Be 1
        $Item[0].Snapshot.Registry[0].Path | Should -Be "HKU\{UserSid}\$Key"
        $Item[0].Snapshot.Registry[0].Name | Should -Be $Value
        $Expect = $Item[0].Expect
        $Expect.Before | Should -Be 'NotApplied'
        $Expect.AfterUndo | Should -Be 'NotApplied'
        $Expect.AfterApplySnapshot.Registry[0].Kind | Should -Be 'DWord'
        $Expect.AfterApplySnapshot.Registry[0].Data | Should -Be ([string]$Target)
        $Expect.NotWrittenTo[0].Path | Should -Be "HKCU\$Key"
        $Expect.NotWrittenTo[0].Name | Should -Be $Value
        @($Expect.KeyPresentAfterUndo) | Should -Be @("HKU\{UserSid}\$Key")
    }
    It '<Case>: wartość startowa jest inna niż docelowa i niż original z katalogu, więc cofnięcie musi wziąć stan z historii' -ForEach $script:SwitchCases {
        $Setup = @(@($script:Cases | Where-Object Name -EQ $Case)[0].Setup)
        $Setup.Count | Should -Be 1
        $Setup[0] | Should -Match ([regex]::Escape("Registry::HKEY_USERS\{UserSid}\$Key' -Name '$Value'"))
        $Start = if ($Setup[0] -match '^Remove-ItemProperty ') { '<RemoveEntry>' } elseif ($Setup[0] -match '^Set-ItemProperty .* -Value (\d+) -Type DWord$') { $Matches[1] } else { throw "nieznany Setup: $($Setup[0])" }
        $Entry = @(@($script:Ux | Where-Object { $_.id -eq $Id })[0].registry)[0]
        $Start | Should -Not -Be ([string]$Target)
        $Start | Should -Not -Be ([string]$Entry.original)
    }
}
