#Requires -Version 5.1
<#
    Testy tools\release\Test-ExternalSources.ps1 (Pester 5+, Windows PowerShell 5.1).

    Instrukcja uruchomienia (z katalogu repo, po "dotnet build DSOptimizer.sln -c Release"):
        Invoke-Pester -Path tools/release/tests/ExternalSources.Tests.ps1

    Opis działania:
        Testy nie łączą się z siecią: odpowiedzi GitHuba, pobranie pliku i podpis są atrapami, a błędy serwera plików udaje
        serwer na 127.0.0.1. Reguły (wydanie, adres,
        przekierowanie, wydawca) są prawdziwe: osobny powershell.exe czyta DSOptimizer.Core.dll z buildu Release.
#>

BeforeAll {
    $script:ScriptPath = Join-Path -Path $PSScriptRoot -ChildPath '..\Test-ExternalSources.ps1'
    . $script:ScriptPath
    $script:Build = Join-Path -Path $PSScriptRoot -ChildPath '..\..\..\src\DSOptimizer.App\bin\Release\net481'
    if (-not (Test-Path -LiteralPath (Join-Path $script:Build 'DSOptimizer.Core.dll'))) {
        throw 'Brak buildu Release. Najpierw: dotnet build DSOptimizer.sln -c Release'
    }

    $script:OldSubject = 'CN=PURSLANE, O=PURSLANE, S=North West, C=SG, OID.2.5.4.15=Business Entity, OID.1.3.6.1.4.1.311.60.2.1.3=SG, SERIALNUMBER=53481265A'
    $script:NewSubject = 'CN=Purslane, O=Purslane, L=Singapore, C=SG, SERIALNUMBER=53481265A, OID.2.5.4.15=Private Organization, OID.1.3.6.1.4.1.311.60.2.1.3=SG'
    $script:ForeignSubject = 'CN=Contoso Ltd, O=Contoso Ltd, L=Singapore, C=SG, SERIALNUMBER=53481265A'
    $script:AssetHost = 'https://release-assets.githubusercontent.com/x'
    $script:Good = [System.Text.Encoding]::ASCII.GetBytes('dobry plik')
    $script:Bad = [System.Text.Encoding]::ASCII.GetBytes('podmieniony')[0..9]

    function New-ReleaseJson([string]$Repo, [string]$Tag, [string]$File, [string]$Url) {
        $Sha = [System.Security.Cryptography.SHA256]::Create()
        $Hash = [System.BitConverter]::ToString($Sha.ComputeHash($script:Good)).Replace('-', '').ToLowerInvariant()
        if (-not $Url) { $Url = "https://github.com/$Repo/releases/download/$Tag/$File" }
        [ordered]@{
            tag_name = $Tag; prerelease = $false; draft = $false
            assets = @([ordered]@{ name = $File; size = $script:Good.Length; digest = "sha256:$Hash"; browser_download_url = $Url })
        } | ConvertTo-Json -Depth 5
    }

    # Atrapa GitHuba: $script:Api = ścieżka -> treść; ścieżka spoza tabeli = 404.
    function Reset-Fakes {
        $script:Api = @{
            'repos/rustdesk/rustdesk/releases/latest'      = New-ReleaseJson 'rustdesk/rustdesk' '1.5.5' 'rustdesk-1.5.5-x86_64.msi'
            'repos/ChrisTitusTech/winutil/releases/latest' = New-ReleaseJson 'ChrisTitusTech/winutil' '26.12.01' 'winutil.ps1'
            'repos/microsoft/winget-pkgs/contents/manifests/g/Good/App'       = '[{"name":"1.2.3","type":"dir"},{"name":"Beta","type":"dir"}]'
            'repos/microsoft/winget-pkgs/contents/manifests/o/Only/Subfolder' = '[{"name":"Beta","type":"dir"}]'
        }
        $script:Subject = $script:NewSubject
        $script:SignatureStatus = 'Valid'
        $script:Hop = $script:AssetHost
        $script:Content = @{ msi = $script:Good; ps1 = $script:Good }
        $script:Saved = New-Object System.Collections.Generic.List[string]
    }

    function New-AppsJson([object[]]$Entries) {
        $Path = Join-Path $TestDrive ('apps-' + [guid]::NewGuid().ToString('N') + '.json')
        [System.IO.File]::WriteAllText($Path, (@{ entries = $Entries } | ConvertTo-Json -Depth 5), (New-Object System.Text.UTF8Encoding($false)))
        return $Path
    }

    $script:Root = 'https://github.com/microsoft/winget-pkgs/tree/master/manifests'
    $script:RustDeskEntry = @{ id = 'install.rustdesk'; github = 'rustdesk/rustdesk'; source = 'https://github.com/rustdesk/rustdesk/releases' }
    $script:GoodEntry = @{ id = 'install.good'; wingetId = 'Good.App'; source = "$script:Root/g/Good/App" }

    function Invoke-Check([object[]]$Entries = @($script:RustDeskEntry, $script:GoodEntry)) {
        Invoke-ExternalSourcesCheck -BuildDirectory $script:Build -AppsJson (New-AppsJson $Entries)
    }
    function Get-Row($Result, [string]$Id) { $Result.Rows | Where-Object { $_.Id -eq $Id } }
}

Describe 'Test-ExternalSources: źródła na atrapach, reguły z programu' {
    BeforeEach {
        Reset-Fakes
        Mock Find-GhPath { 'X:\atrapa\gh.exe' }
        Mock Invoke-GhApi {
            if ($script:Api.ContainsKey($Endpoint)) { return [pscustomobject]@{ Found = $true; Body = $script:Api[$Endpoint] } }
            return [pscustomobject]@{ Found = $false; Body = $null }
        }
        Mock Save-SourceFile {
            $script:Saved.Add($Path)
            [System.IO.File]::WriteAllBytes($Path, [byte[]]$script:Content[[System.IO.Path]::GetExtension($Path).TrimStart('.')])
            return $script:Hop
        }
        Mock Get-SourceSignature { [pscustomobject]@{ Status = $script:SignatureStatus; Subject = $script:Subject } }
    }

    It 'wszystko dobre: podmiot 1.5.5 = OK, kod 0, pliki w nowym folderze w TEMP i usunięte na końcu' {
        $Result = Invoke-Check
        $Result.ExitCode | Should -Be 0
        @($Result.Rows | Where-Object Status -ne 'OK').Count | Should -Be 0
        @($Result.Rows | ForEach-Object Id) | Should -Be @('rustdesk/rustdesk', 'ChrisTitusTech/winutil', 'install.good')
        $script:Saved.Count | Should -Be 2
        foreach ($Path in $script:Saved) {
            $Path | Should -BeLike ([System.IO.Path]::GetTempPath() + 'dso-zrodla-*')
            Test-Path -LiteralPath (Split-Path $Path) | Should -BeFalse
        }
    }

    It 'stary podmiot (PURSLANE, 1.5.0) = OK' {
        $script:Subject = $script:OldSubject
        $Result = Invoke-Check
        (Get-Row $Result 'rustdesk/rustdesk').Status | Should -Be 'OK'
        $Result.ExitCode | Should -Be 0
    }

    It 'obcy wydawca = BŁĄD z podmiotem w opisie, kod 1' {
        $script:Subject = $script:ForeignSubject
        $Result = Invoke-Check
        $Row = Get-Row $Result 'rustdesk/rustdesk'
        $Row.Status | Should -Be 'BŁĄD'
        $Row.Detail | Should -BeLike '*Contoso*'
        $Result.ExitCode | Should -Be 1
    }

    It 'dobry podmiot, ale podpis <_> = BŁĄD' -ForEach 'HashMismatch', 'NotSigned', 'NotTrusted' {
        $script:SignatureStatus = $_
        $Row = Get-Row (Invoke-Check) 'rustdesk/rustdesk'
        $Row.Status | Should -Be 'BŁĄD'
        $Row.Detail | Should -BeLike "*$_*"
    }

    It 'zły skrót pliku <Ext> = BŁĄD tylko tego źródła' -ForEach @(
        @{ Ext = 'msi'; Id = 'rustdesk/rustdesk' }
        @{ Ext = 'ps1'; Id = 'ChrisTitusTech/winutil' }
    ) {
        $script:Content[$Ext] = $script:Bad
        $Result = Invoke-Check
        $Failed = @($Result.Rows | Where-Object Status -eq 'BŁĄD')
        $Failed.Count | Should -Be 1
        $Failed[0].Id | Should -Be $Id
        $Failed[0].Detail | Should -BeLike '*SHA256*'
        $Result.ExitCode | Should -Be 1
    }

    It 'adres pobrania spoza reguły programu = BŁĄD i nic nie jest pobierane' {
        $script:Api['repos/rustdesk/rustdesk/releases/latest'] = New-ReleaseJson 'rustdesk/rustdesk' '1.5.5' 'rustdesk-1.5.5-x86_64.msi' 'https://example.com/rustdesk-1.5.5-x86_64.msi'
        (Get-Row (Invoke-Check) 'rustdesk/rustdesk').Status | Should -Be 'BŁĄD'
        @($script:Saved | Where-Object { $_ -like '*.msi' }).Count | Should -Be 0
    }

    It 'przekierowanie na serwer, którego program nie przyjmie = BŁĄD z adresem' {
        $script:Hop = 'https://nowy-serwer.example.com/plik'
        $Row = Get-Row (Invoke-Check) 'rustdesk/rustdesk'
        $Row.Status | Should -Be 'BŁĄD'
        $Row.Detail | Should -BeLike '*nowy-serwer.example.com*'
    }

    It 'wydanie bez MSI, odrzucone przez program albo brak repo = BŁĄD' {
        $script:Api['repos/rustdesk/rustdesk/releases/latest'] = New-ReleaseJson 'rustdesk/rustdesk' '1.5.5' 'rustdesk-1.5.5-x86_64.exe'
        $script:Api['repos/ChrisTitusTech/winutil/releases/latest'] = New-ReleaseJson 'ChrisTitusTech/winutil' 'v-nowy' 'winutil.ps1'
        $Result = Invoke-Check
        @($Result.Rows | Where-Object Status -eq 'BŁĄD').Count | Should -Be 2
        $script:Api.Remove('repos/rustdesk/rustdesk/releases/latest')
        (Get-Row (Invoke-Check) 'rustdesk/rustdesk').Status | Should -Be 'BŁĄD'
    }

    It 'brak manifestu, folder bez wersji, zły adres i pozycja bez znanego źródła = BŁĄD z id' {
        $Result = Invoke-Check @(
            $script:GoodEntry
            @{ id = 'install.missing'; wingetId = 'No.Such'; source = "$script:Root/n/No/Such" }
            @{ id = 'install.onlysub'; wingetId = 'Only.Subfolder'; source = "$script:Root/o/Only/Subfolder" }
            @{ id = 'install.badurl'; wingetId = 'Bad.Url'; source = 'https://example.com/manifests/b/Bad/Url' }
            @{ id = 'install.nosource'; wingetId = 'No.Source' }
            @{ id = 'install.other'; github = 'other/repo'; source = 'https://github.com/other/repo/releases' }
        )
        $Result.ExitCode | Should -Be 1
        @($Result.Rows | Where-Object Status -eq 'BŁĄD' | ForEach-Object Id) |
            Should -Be @('install.missing', 'install.onlysub', 'install.badurl', 'install.nosource', 'install.other')
    }

    It 'pusta lista pozycji = kod 2, nie cichy sukces' {
        (Invoke-Check @()).ExitCode | Should -Be 2
    }

    It 'brak sieci w trakcie = kod 2, folder roboczy usunięty' {
        Mock Save-SourceFile { $script:Saved.Add($Path); throw (New-Object System.Net.WebException 'brak sieci') }
        $Result = Invoke-Check
        $Result.ExitCode | Should -Be 2
        $Result.Message | Should -BeLike '*brak sieci*'
        Test-Path -LiteralPath (Split-Path $script:Saved[0]) | Should -BeFalse
    }

    It 'brak DSOptimizer.Core.dll = kod 2, bez zapytań' {
        (Invoke-ExternalSourcesCheck -BuildDirectory $TestDrive -AppsJson (New-AppsJson @($script:GoodEntry))).ExitCode | Should -Be 2
        Should -Invoke Invoke-GhApi -Times 0 -Exactly
    }
}

Describe 'Test-ExternalSources: gh' {
    BeforeAll {
        function New-FakeGh([string[]]$Lines) {
            $Path = Join-Path $TestDrive ('gh-' + [guid]::NewGuid().ToString('N') + '.cmd')
            [System.IO.File]::WriteAllLines($Path, (@('@echo off') + $Lines), [System.Text.Encoding]::ASCII)
            return $Path
        }
    }
    It 'odpowiedź = Found z treścią' {
        $Result = Invoke-GhApi -GhPath (New-FakeGh 'echo [{"name":"1.0"}]') -Endpoint 'repos/x'
        $Result.Found | Should -BeTrue
        $Result.Body.Trim() | Should -Be '[{"name":"1.0"}]'
    }
    It '404 = nie znaleziono' {
        $Gh = New-FakeGh 'echo {"message":"Not Found","status":"404"}', 'echo gh: Not Found (HTTP 404) 1>&2', 'exit /b 1'
        (Invoke-GhApi -GhPath $Gh -Endpoint 'repos/x').Found | Should -BeFalse
    }
    It 'brak sieci, limit zapytań i błąd serwera = WebException (nie da się sprawdzić)' {
        foreach ($Line in 'error connecting to api.github.com', 'gh: rate limit (HTTP 403)', 'gh: Server Error (HTTP 502)') {
            $Gh = New-FakeGh "echo $Line 1>&2", 'exit /b 1'
            { Invoke-GhApi -GhPath $Gh -Endpoint 'repos/x' } | Should -Throw -ExceptionType ([System.Net.WebException])
        }
    }
    It 'bez gh cały skrypt kończy się kodem 2' {
        $OldPath = $env:PATH
        try {
            $env:PATH = $TestDrive
            $Global:LASTEXITCODE = $null
            $Text = & $script:ScriptPath -BuildDirectory $script:Build *>&1 | Out-String
            $Code = $LASTEXITCODE
        }
        finally { $env:PATH = $OldPath }
        $Code | Should -Be 2
        $Text | Should -BeLike '*gh*'
    }
    It 'pobranie odmawia adresu innego niż https, zanim cokolwiek zapisze' {
        $Path = Join-Path $TestDrive 'nie-ma.bin'
        { Save-SourceFile -Url 'http://127.0.0.1:9/x' -Path $Path -MaxBytes 10 } | Should -Throw '*https*'
        Test-Path -LiteralPath $Path | Should -BeFalse
    }
}

Describe 'Test-ExternalSources: awaria serwera plików to brak wyniku, nie złe źródło' {
    BeforeAll {
        $script:RealOpen = ${function:Open-SourceResponse}
        # Jedno połączenie na 127.0.0.1: odczyt zapytania, odpowiedź (może być pusta albo ucięta) i zamknięcie, z -Reset przez RST.
        function Start-FakeServer([string]$Reply, [switch]$Reset) {
            $Listener = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, 0)
            $Listener.Start()
            $script:Listener = $Listener
            $script:Server = [powershell]::Create()
            $null = $script:Server.AddScript({
                    param($Listener, $Reply, $Reset)
                    $Client = $Listener.AcceptTcpClient()
                    $Stream = $Client.GetStream()
                    $null = $Stream.Read((New-Object byte[] 8192), 0, 8192)
                    $Bytes = [System.Text.Encoding]::ASCII.GetBytes($Reply)
                    $Stream.Write($Bytes, 0, $Bytes.Length)
                    if ($Reset) { Start-Sleep -Milliseconds 300; $Client.LingerState = New-Object System.Net.Sockets.LingerOption($true, 0) }
                    $Client.Close()
                }).AddArgument($Listener).AddArgument($Reply).AddArgument([bool]$Reset)
            $null = $script:Server.BeginInvoke()
            $script:FakeUrl = [uri]"http://127.0.0.1:$($Listener.LocalEndpoint.Port)/plik"
        }
        function Get-Failure([scriptblock]$Action) {
            # Tak działa skrypt przy zwykłym uruchomieniu; bez tego odczyt brakującej właściwości nie byłby błędem.
            Set-StrictMode -Version Latest
            try { $null = & $Action } catch { return $_.Exception }
        }
    }
    AfterEach {
        $script:Listener.Stop()
        $script:Server.Dispose()
    }

    It 'zerwane połączenie bez odpowiedzi = WebException' {
        Start-FakeServer -Reply '' -Reset
        Get-Failure { Open-SourceResponse -Uri $script:FakeUrl } | Should -BeOfType ([System.Net.WebException])
    }
    It 'odpowiedź <_> = WebException z kodem' -ForEach 500, 503 {
        Start-FakeServer -Reply "HTTP/1.1 $_ X`r`nContent-Length: 0`r`nConnection: close`r`n`r`n"
        $Failure = Get-Failure { Open-SourceResponse -Uri $script:FakeUrl }
        $Failure | Should -BeOfType ([System.Net.WebException])
        $Failure.Message | Should -BeLike "*$_*"
    }
    It 'odpowiedź 404 = błąd źródła z kodem, nie WebException' {
        Start-FakeServer -Reply "HTTP/1.1 404 Not Found`r`nContent-Length: 0`r`nConnection: close`r`n`r`n"
        $Failure = Get-Failure { Open-SourceResponse -Uri $script:FakeUrl }
        $Failure | Should -Not -BeOfType ([System.Net.WebException])
        $Failure.Message | Should -BeLike '*404*'
    }
    It 'połączenie zerwane w trakcie pobierania (reset: <Reset>) = WebException' -ForEach @(@{ Reset = $true }, @{ Reset = $false }) {
        Mock Open-SourceResponse { & $script:RealOpen -Uri $script:FakeUrl }
        Start-FakeServer -Reply "HTTP/1.1 200 OK`r`nContent-Length: 10`r`nConnection: close`r`n`r`nabc" -Reset:$Reset
        $Path = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        Get-Failure { Save-SourceFile -Url 'https://example.com/plik' -Path $Path -MaxBytes 10 } | Should -BeOfType ([System.Net.WebException])
    }
    It 'cały plik = zapisany, bez skoków' {
        Mock Open-SourceResponse { & $script:RealOpen -Uri $script:FakeUrl }
        Start-FakeServer -Reply "HTTP/1.1 200 OK`r`nContent-Length: 10`r`nConnection: close`r`n`r`ndobry plik"
        $Path = Join-Path $TestDrive 'caly.bin'
        @(Save-SourceFile -Url 'https://example.com/plik' -Path $Path -MaxBytes 10).Count | Should -Be 0
        [System.IO.File]::ReadAllText($Path) | Should -Be 'dobry plik'
    }
    It 'awaria opakowana przez PowerShell też kończy sprawdzanie, a nie daje wiersza BŁĄD' {
        Start-FakeServer -Reply '' -Reset
        $Failure = Get-Failure { New-SourceRow -Id 'x' -Check { Open-SourceResponse -Uri $script:FakeUrl } }
        $Failure | Should -BeOfType ([System.Net.WebException])
    }
}

Describe 'Test-ExternalSources: treść skryptu' {
    It 'nie uruchamia pobranych plików ani instalatorów' {
        $Text = [System.IO.File]::ReadAllText($script:ScriptPath, [System.Text.Encoding]::UTF8)
        foreach ($Word in 'Start-Process', 'msiexec', 'Invoke-Expression', 'winget ', 'Diagnostics.Process', 'Invoke-Item') {
            $Text.IndexOf($Word, [System.StringComparison]::OrdinalIgnoreCase) | Should -Be -1 -Because $Word
        }
    }
    It 'operator & woła tylko gh i powershell.exe z regułami' {
        $Ast = [System.Management.Automation.Language.Parser]::ParseFile((Resolve-Path $script:ScriptPath).Path, [ref]$null, [ref]$null)
        $Calls = $Ast.FindAll({ param($N) $N -is [System.Management.Automation.Language.CommandAst] -and $N.InvocationOperator -eq 'Ampersand' }, $true)
        @($Calls | ForEach-Object { $_.CommandElements[0].Extent.Text } | Sort-Object -Unique) | Should -Be @('$GhPath', '$PowerShellPath')
    }
    It 'pliki mają BOM UTF-8' {
        foreach ($Path in $script:ScriptPath, (Join-Path $PSScriptRoot 'ExternalSources.Tests.ps1')) {
            [System.IO.File]::ReadAllBytes($Path)[0..2] | Should -Be @(0xEF, 0xBB, 0xBF)
        }
    }
}
