#Requires -Version 5.1
<#
Instrukcja uruchomienia:
    Ręcznie przed wydaniem, po "dotnet build DSOptimizer.sln -c Release". Wymaga sieci i zalogowanego gh; nie działa w CI.
        .\tools\release\Test-ExternalSources.ps1 [-BuildDirectory <katalog z DSOptimizer.Core.dll>] [-AppsJson <plik>]
    Kody wyjścia: 0 = wszystko dobre, 1 = co najmniej jeden BŁĄD, 2 = nie dało się sprawdzić (brak gh, sieci albo buildu,
    zerwane połączenie, błąd serwera 5xx).

Opis działania:
    Sprawdza na prawdziwych źródłach, czy to, co program pobiera z internetu, nadal istnieje i przechodzi jego reguły:
    - RustDesk i WinUtil: ostatnie wydanie z GitHuba, adres pliku, przekierowania, rozmiar i SHA256, a dla RustDeska też
      podpis i wydawca. Reguły są z programu (RustDeskSource, WinUtilSource), nie z kopii w skrypcie.
    - Pozycje z apps.json: czy folder manifestu z pola "source" istnieje w microsoft/winget-pkgs i ma jakąś wersję.
    Granica: „OK” przy pozycji z apps.json znaczy tylko, że manifest ma wersję. Nie mówi, że instalacja się uda ani że program ją
    potem rozpozna (nowsza wersja albo nowszy App Installer może użyć innego typu instalatora); to sprawdza dopiero instalacja na VM.
    Reguły pochodzą z ostatniego buildu, więc po zmianie kodu najpierw go odśwież.
    DSOptimizer.Core.dll ładuje osobny powershell.exe, bo załadowana w tej sesji blokowałaby plik kolejnemu buildowi.
    Pliki trafiają do nowego folderu w %TEMP%, są tylko czytane (nigdy uruchamiane) i na końcu usuwane.
    Przy dot-source (testy) tylko definicje funkcji.
#>
[CmdletBinding()]
param(
    [string]$BuildDirectory,
    [string]$AppsJson
)

$SourceStatusOk = 'OK'
$SourceStatusError = 'BŁĄD'

# Wykonywane w osobnym procesie: jedyne miejsce, które ładuje kod programu. Wejście z pliku JSON, wynik jako obiekt.
$SourceRules = {
    param([string]$CoreDll, [string]$RequestPath)
    $ErrorActionPreference = 'Stop'
    $null = [System.Reflection.Assembly]::LoadFrom($CoreDll)
    $Request = [System.IO.File]::ReadAllText($RequestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
    $Source = switch ($Request.Source) {
        'rustdesk' { [DSOptimizer.Core.Install.RustDeskSource] }
        'winutil' { [DSOptimizer.Core.Tools.WinUtilSource] }
        default { throw "Nieznane źródło: $($Request.Source)" }
    }
    if ($Request.Operation -eq 'release') {
        $Release = $null
        $Refusal = $null
        $Body = [System.IO.File]::ReadAllText($Request.BodyPath, [System.Text.Encoding]::UTF8)
        if (-not $Source::TryParseRelease($Body, [ref]$Release, [ref]$Refusal)) {
            return [pscustomobject]@{ Accepted = $false; Refusal = $Refusal }
        }
        [pscustomobject]@{
            Accepted   = $true
            Tag        = $Release.Tag
            Url        = $Release.DownloadUrl.OriginalString
            UrlAllowed = $Source::IsAllowedDownloadUrl($Release.DownloadUrl, $Release)
            Size       = $Release.Size
            Sha256     = $Release.Sha256
        }
    }
    else {
        [pscustomobject]@{
            RefusedHops   = @($Request.Hops | Where-Object { -not $Source::IsAllowedRedirect([uri]$_) })
            SignerTrusted = if ($Request.Source -eq 'rustdesk') { $Source::IsTrustedSigner($Request.Subject) } else { $true }
        }
    }
}

function Invoke-SourceRules {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$CoreDll,
        [Parameter(Mandatory)][string]$WorkDirectory,
        [Parameter(Mandatory)][hashtable]$Request
    )
    $RequestPath = Join-Path -Path $WorkDirectory -ChildPath 'request.json'
    [System.IO.File]::WriteAllText($RequestPath, ($Request | ConvertTo-Json -Depth 4), (New-Object System.Text.UTF8Encoding($false)))
    $PowerShellPath = Join-Path -Path $env:SystemRoot -ChildPath 'System32\WindowsPowerShell\v1.0\powershell.exe'
    $Result = & $PowerShellPath -NoProfile -NonInteractive -Command $SourceRules -args $CoreDll, $RequestPath
    if ($null -eq $Result) { throw 'Proces z regułami programu nie zwrócił wyniku.' }
    return $Result
}

function Find-GhPath {
    $Command = Get-Command -Name 'gh' -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -ne $Command) { return $Command.Source }
}

# Found = $false tylko przy odpowiedzi 404. Każda inna porażka to WebException: nie wiadomo, czy źródło jest dobre.
function Invoke-GhApi {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$GhPath,
        [Parameter(Mandatory)][string]$Endpoint
    )
    $ErrorActionPreference = 'Continue'
    $OldEncoding = [Console]::OutputEncoding
    try {
        try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding($false) } catch [System.IO.IOException] { $null = $_ }
        $Output = @(& $GhPath api $Endpoint 2>&1)
        $Code = $LASTEXITCODE
    }
    finally {
        try { [Console]::OutputEncoding = $OldEncoding } catch [System.IO.IOException] { $null = $_ }
    }
    if ($Code -eq 0) {
        $Body = @($Output | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] }) -join "`n"
        return [pscustomobject]@{ Found = $true; Body = $Body }
    }
    $Failure = @($Output | Where-Object { $_ -is [System.Management.Automation.ErrorRecord] } | ForEach-Object { $_.Exception.Message }) -join ' '
    if ($Failure -match '\(HTTP 404\)') { return [pscustomobject]@{ Found = $false; Body = $null } }
    throw (New-Object System.Net.WebException "gh api ${Endpoint}: kod $Code. $Failure")
}

# Awaria sieci albo serwera (brak odpowiedzi, 5xx) to WebException: nie wiadomo, czy źródło jest dobre. Inny kod błędu = złe źródło.
function Open-SourceResponse {
    [CmdletBinding()]
    param([Parameter(Mandatory)][uri]$Uri)
    $Request = [System.Net.HttpWebRequest]::Create($Uri)
    $Request.AllowAutoRedirect = $false
    $Request.UserAgent = 'release-source-check'
    $Request.Timeout = 30000
    $Request.ReadWriteTimeout = 60000
    try { return $Request.GetResponse() }
    catch [System.Net.WebException] {
        # PowerShell może opakować wyjątek, a w środku WebException bywa SocketException bez pola Response.
        $Failure = $_.Exception
        while ($Failure -isnot [System.Net.WebException]) { $Failure = $Failure.InnerException }
        if ($null -eq $Failure.Response) { throw (New-Object System.Net.WebException("$($Failure.Message) ($Uri)", $Failure)) }
        $Code = [int]$Failure.Response.StatusCode
        $Failure.Response.Dispose()
        if ($Code -ge 500) { throw (New-Object System.Net.WebException("Serwer odpowiedział kodem ${Code}: $Uri", $Failure)) }
        throw "Serwer odpowiedział kodem ${Code}: $Uri"
    }
}

# Pobiera plik z ręcznym śledzeniem przekierowań; zwraca adresy skoków, które potem ocenia reguła programu.
function Save-SourceFile {
    [CmdletBinding()]
    [OutputType([string[]])]
    param(
        [Parameter(Mandatory)][string]$Url,
        [Parameter(Mandatory)][string]$Path,
        [Parameter(Mandatory)][long]$MaxBytes
    )
    [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.ServicePointManager]::SecurityProtocol -bor [System.Net.SecurityProtocolType]::Tls12
    $Hops = New-Object System.Collections.Generic.List[string]
    $Current = [uri]$Url
    for ($Step = 0; $Step -le 5; $Step++) {
        if ($Current.Scheme -ne 'https') { throw "Adres nie jest https: $Current" }
        $Response = Open-SourceResponse -Uri $Current
        try {
            if ([int]$Response.StatusCode -ge 300) {
                $Current = New-Object System.Uri($Current, $Response.Headers['Location'])
                $Hops.Add($Current.AbsoluteUri)
                continue
            }
            $Read = $Response.GetResponseStream()
            $Write = New-Object System.IO.FileStream($Path, [System.IO.FileMode]::CreateNew)
            try {
                $Buffer = New-Object byte[] 81920
                $Total = 0L
                while ($true) {
                    try { $Count = $Read.Read($Buffer, 0, $Buffer.Length) }
                    catch { throw (New-Object System.Net.WebException("Połączenie zerwane w trakcie pobierania: $Current", $_.Exception)) }
                    if ($Count -le 0) { break }
                    $Total += $Count
                    if ($Total -gt $MaxBytes) { throw "Plik jest większy niż $MaxBytes B z opisu wydania." }
                    $Write.Write($Buffer, 0, $Count)
                }
                if ($Response.ContentLength -ge 0 -and $Total -lt $Response.ContentLength) {
                    throw (New-Object System.Net.WebException "Połączenie zerwane po $Total z $($Response.ContentLength) B: $Current")
                }
            }
            finally { $Write.Dispose(); $Read.Dispose() }
            return $Hops.ToArray()
        }
        finally { $Response.Dispose() }
    }
    throw "Za dużo przekierowań: $Url"
}

function Get-SourceSignature {
    [CmdletBinding()]
    param([Parameter(Mandatory)][string]$Path)
    $Signature = Get-AuthenticodeSignature -LiteralPath $Path
    $Subject = if ($null -ne $Signature.SignerCertificate) { $Signature.SignerCertificate.Subject }
    return [pscustomobject]@{ Status = [string]$Signature.Status; Subject = $Subject }
}

# Zwraca opis dobrego źródła; każda porażka to wyjątek z powodem.
function Test-GitHubRelease {
    [CmdletBinding()]
    [OutputType([string])]
    param(
        [Parameter(Mandatory)][ValidateSet('rustdesk', 'winutil')][string]$Source,
        [Parameter(Mandatory)][string]$Repository,
        [Parameter(Mandatory)][string]$GhPath,
        [Parameter(Mandatory)][string]$CoreDll,
        [Parameter(Mandatory)][string]$WorkDirectory
    )
    $Response = Invoke-GhApi -GhPath $GhPath -Endpoint "repos/$Repository/releases/latest"
    if (-not $Response.Found) { throw 'GitHub nie ma takiego repo albo ostatniego wydania (404).' }
    $BodyPath = Join-Path -Path $WorkDirectory -ChildPath "$Source.json"
    [System.IO.File]::WriteAllText($BodyPath, $Response.Body, (New-Object System.Text.UTF8Encoding($false)))

    $Release = Invoke-SourceRules -CoreDll $CoreDll -WorkDirectory $WorkDirectory -Request @{ Operation = 'release'; Source = $Source; BodyPath = $BodyPath }
    if (-not $Release.Accepted) {
        $Reason = if ($Release.Refusal) { $Release.Refusal } else { 'wydanie nie ma pliku, którego szuka program' }
        throw "Program odrzuca wydanie: $Reason."
    }
    if (-not $Release.UrlAllowed) { throw "Program odrzuca adres pliku: $($Release.Url)" }

    $Extension = if ($Source -eq 'rustdesk') { 'msi' } else { 'ps1' }
    $FilePath = Join-Path -Path $WorkDirectory -ChildPath "$Source.$Extension"
    $Hops = @(Save-SourceFile -Url $Release.Url -Path $FilePath -MaxBytes $Release.Size)
    $Length = (Get-Item -LiteralPath $FilePath).Length
    if ($Length -ne $Release.Size) { throw "Plik ma $Length B, a wydanie podaje $($Release.Size) B." }
    $Hash = (Get-FileHash -LiteralPath $FilePath -Algorithm SHA256).Hash
    if ($Hash -ne $Release.Sha256) { throw "SHA256 pliku ($Hash) różni się od podanego w wydaniu ($($Release.Sha256))." }

    $Signature = if ($Source -eq 'rustdesk') { Get-SourceSignature -Path $FilePath }
    $Subject = if ($null -ne $Signature) { $Signature.Subject }
    $Verdict = Invoke-SourceRules -CoreDll $CoreDll -WorkDirectory $WorkDirectory -Request @{ Operation = 'verify'; Source = $Source; Hops = $Hops; Subject = $Subject }
    if (@($Verdict.RefusedHops).Count -gt 0) { throw "Program odrzuca przekierowanie na: $(@($Verdict.RefusedHops | ForEach-Object { ([uri]$_).Host }) -join ', ')" }
    if ($null -eq $Signature) { return "$($Release.Tag), $Length B, SHA256 zgodny" }
    if ($Signature.Status -ne 'Valid') { throw "Podpis pliku: $($Signature.Status) ($Subject)" }
    if (-not $Verdict.SignerTrusted) { throw "Program odrzuca wydawcę: $Subject" }
    return "$($Release.Tag), $Length B, SHA256 zgodny, podpis: $Subject"
}

# Zwraca najwyżej opis; każda porażka to wyjątek z powodem.
function Test-PackageManifest {
    [CmdletBinding()]
    [OutputType([string])]
    param(
        [Parameter(Mandatory)][AllowEmptyString()][string]$SourceUrl,
        [Parameter(Mandatory)][string]$GhPath
    )
    if ($SourceUrl -cnotmatch '^https://github\.com/microsoft/winget-pkgs/tree/master/(manifests(?:/[A-Za-z0-9_+-][A-Za-z0-9._+-]*)+)\z') {
        throw "Pole source nie wskazuje folderu w microsoft/winget-pkgs: '$SourceUrl'"
    }
    $Path = $Matches[1]
    $Response = Invoke-GhApi -GhPath $GhPath -Endpoint "repos/microsoft/winget-pkgs/contents/$Path"
    if (-not $Response.Found) { throw "Nie ma manifestu (404): $Path" }
    # Folder może zostać dla pakietów pochodnych (np. Beta), gdy sam pakiet zniknął, więc musi być choć jedna wersja.
    $Items = $Response.Body | ConvertFrom-Json
    $Versions = @($Items | Where-Object { $_.type -eq 'dir' -and $_.name -match '^v?[0-9]' })
    if ($Versions.Count -eq 0) { throw "Folder nie ma żadnej wersji: $Path" }
    return $Path
}

function Get-EntryField {
    param([Parameter(Mandatory)][object]$Entry, [Parameter(Mandatory)][string]$Name)
    $Property = $Entry.PSObject.Properties[$Name]
    if ($null -eq $Property) { return '' }
    return [string]$Property.Value
}

function New-SourceRow {
    param([Parameter(Mandatory)][string]$Id, [Parameter(Mandatory)][scriptblock]$Check)
    try { return [pscustomobject]@{ Status = $SourceStatusOk; Id = $Id; Detail = [string](. $Check) } }
    catch [System.Net.WebException] { throw }
    catch { return [pscustomobject]@{ Status = $SourceStatusError; Id = $Id; Detail = $_.Exception.Message } }
}

function Invoke-ExternalSourcesCheck {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$BuildDirectory,
        [Parameter(Mandatory)][string]$AppsJson
    )
    $ErrorActionPreference = 'Stop'
    $Rows = New-Object System.Collections.Generic.List[object]
    $WorkDirectory = $null
    $Message = ''
    $ExitCode = 2
    try {
        $GhPath = Find-GhPath
        if (-not $GhPath) { throw 'Brak programu gh (GitHub CLI) w PATH.' }
        $CoreDll = Join-Path -Path $BuildDirectory -ChildPath 'DSOptimizer.Core.dll'
        if (-not (Test-Path -LiteralPath $CoreDll -PathType Leaf)) { throw "Brak pliku $CoreDll. Najpierw: dotnet build DSOptimizer.sln -c Release" }
        $CoreDll = (Resolve-Path -LiteralPath $CoreDll).ProviderPath
        $Entries = @(([System.IO.File]::ReadAllText($AppsJson, [System.Text.Encoding]::UTF8) | ConvertFrom-Json).entries)
        if ($Entries.Count -eq 0) { throw "Brak pozycji w $AppsJson" }

        $WorkDirectory = Join-Path -Path ([System.IO.Path]::GetTempPath()) -ChildPath ('dso-zrodla-' + [guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $WorkDirectory
        $Common = @{ GhPath = $GhPath; CoreDll = $CoreDll; WorkDirectory = $WorkDirectory }
        $Rows.Add((New-SourceRow -Id 'rustdesk/rustdesk' -Check { Test-GitHubRelease -Source rustdesk -Repository 'rustdesk/rustdesk' @Common }))
        $Rows.Add((New-SourceRow -Id 'ChrisTitusTech/winutil' -Check { Test-GitHubRelease -Source winutil -Repository 'ChrisTitusTech/winutil' @Common }))
        foreach ($Entry in $Entries) {
            # RustDesk z tej listy to pierwszy wiersz tabeli; innego repo program nie obsługuje.
            if ((Get-EntryField $Entry 'github') -ceq 'rustdesk/rustdesk') { continue }
            $Rows.Add((New-SourceRow -Id (Get-EntryField $Entry 'id') -Check {
                        if (-not (Get-EntryField $Entry 'wingetId')) { throw 'Pozycja bez wingetId i bez znanego repo GitHuba.' }
                        Test-PackageManifest -SourceUrl (Get-EntryField $Entry 'source') -GhPath $GhPath
                    }))
        }
        $Failed = @($Rows | Where-Object { $_.Status -ne $SourceStatusOk }).Count
        $Message = "Źródła: $($Rows.Count), błędy: $Failed."
        $ExitCode = if ($Failed -eq 0) { 0 } else { 1 }
    }
    catch {
        $Message = "Nie udało się sprawdzić wszystkich źródeł: $($_.Exception.Message)"
    }
    finally {
        if ($WorkDirectory -and (Test-Path -LiteralPath $WorkDirectory)) { Remove-Item -LiteralPath $WorkDirectory -Recurse -Force }
    }
    return [pscustomobject]@{ ExitCode = $ExitCode; Rows = $Rows.ToArray(); Message = $Message }
}

# Przy dot-sourcingu (testy) tylko definicje; przebieg tylko przy zwykłym wywołaniu skryptu.
if ($MyInvocation.InvocationName -ne '.') {
    Set-StrictMode -Version Latest
    $RepoRoot = Join-Path -Path $PSScriptRoot -ChildPath '..\..'
    if (-not $BuildDirectory) { $BuildDirectory = Join-Path -Path $RepoRoot -ChildPath 'src\DSOptimizer.App\bin\Release\net481' }
    if (-not $AppsJson) { $AppsJson = Join-Path -Path $RepoRoot -ChildPath 'src\DSOptimizer.Catalog\catalog\apps.json' }
    $Result = Invoke-ExternalSourcesCheck -BuildDirectory $BuildDirectory -AppsJson $AppsJson
    foreach ($Row in $Result.Rows) { Write-Output ('{0,-5} {1,-28} {2}' -f $Row.Status, $Row.Id, $Row.Detail) }
    Write-Output $Result.Message
    exit $Result.ExitCode
}
