#Requires -Version 5.1
<#
    Testy tools\i18n\Get-MissingTranslations.ps1 (Pester 5+, Windows PowerShell 5.1).

    Instrukcja uruchomienia (z katalogu repo):
        Invoke-Pester -Path tools/i18n/tests

    Opis działania:
        Każdy test buduje w TestDrive małe drzewo (src\*.cs, src\*.xaml, plik tłumaczeń) i uruchamia skrypt w osobnym
        procesie powershell.exe (kod wyjścia z $LASTEXITCODE). Dziecko ustawia wyjście konsoli na UTF-8, a rodzic czyta
        je tak samo, więc polskie znaki nie zależą od strony kodowej.
#>

BeforeAll {
    $script:ScriptPath = (Resolve-Path -Path (Join-Path -Path $PSScriptRoot -ChildPath '..\Get-MissingTranslations.ps1')).Path
    $script:Utf8NoBom = New-Object -TypeName System.Text.UTF8Encoding -ArgumentList $false

    function script:New-TestTree {
        param(
            [hashtable]$Files = @{},
            [string]$Translations = '{"language":"en","entries":[]}'
        )

        $Root = Join-Path -Path $TestDrive -ChildPath ([guid]::NewGuid().ToString('N'))
        $TranslationDirectory = Join-Path -Path $Root -ChildPath 'src\DSOptimizer.Core\Localization\Translations'
        $null = New-Item -ItemType Directory -Path $TranslationDirectory -Force
        [System.IO.File]::WriteAllText((Join-Path -Path $TranslationDirectory -ChildPath 'x.json'), $Translations, $script:Utf8NoBom)
        [System.IO.File]::WriteAllText((Join-Path -Path $Root -ChildPath 'src\Empty.cs'), 'class Empty { }', $script:Utf8NoBom)
        foreach ($Name in $Files.Keys) {
            $Path = Join-Path -Path $Root -ChildPath $Name
            $null = New-Item -ItemType Directory -Path (Split-Path -Path $Path -Parent) -Force
            [System.IO.File]::WriteAllText($Path, $Files[$Name], $script:Utf8NoBom)
        }
        return $Root
    }

    function script:Invoke-Report {
        param(
            [string]$Root,
            [switch]$FailOnMissing,
            [string]$ScriptPath = $script:ScriptPath,
            [string]$WorkDirectory = $TestDrive
        )

        $Arguments = ''
        if ($Root) { $Arguments += " -Root '$Root'" }
        if ($FailOnMissing) { $Arguments += ' -FailOnMissing' }
        $Command = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; Set-Location -LiteralPath '$WorkDirectory'; & '$ScriptPath'$Arguments; exit `$LASTEXITCODE"
        $Previous = [Console]::OutputEncoding
        [Console]::OutputEncoding = [System.Text.Encoding]::UTF8
        try {
            $Lines = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -Command $Command)
            $Code = $LASTEXITCODE
        }
        finally {
            [Console]::OutputEncoding = $Previous
        }
        return [pscustomobject]@{ Lines = $Lines; Text = ($Lines -join "`n"); Code = $Code }
    }

    function script:Get-DocsStamp {
        # Odcisk liczony niezależnie od skryptów: SHA-256 bajtów UTF-8 polskiego tekstu z końcami linii LF. Ścieżka z '\'
        # zamienianym na '/', żeby test nie zawierał literalnych odnośników do docs (pilnuje ich RepoDocsLinksTests).
        param([string]$Source, [string]$Text)
        $Bytes = $script:Utf8NoBom.GetBytes($Text.Replace("`r`n", "`n"))
        $Sha = [System.Security.Cryptography.SHA256]::Create()
        try { $Hash = $Sha.ComputeHash($Bytes) } finally { $Sha.Dispose() }
        return ('<!-- source: {0} sha256: {1} -->' -f $Source.Replace('\', '/'), (($Hash | ForEach-Object { $_.ToString('x2') }) -join ''))
    }
}
Describe 'Get-MissingTranslations.ps1' {
    It 'tekst z tłumaczeniem nie jest brakiem' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Zapisz");' } -Translations '{"language":"en","entries":[{"pl":"Zapisz","en":"Save"}]}'
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It 'brakujący tekst jest raportowany z plikiem i linią' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = "// start`r`nvar s = L.T(`"Zapisz`");`r`n" }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Brak tłumaczenia \(1\)'
        $Result.Text | Should -Match 'src/A\.cs:2  Zapisz'
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
    }

    It 'L.F daje klucz z symbolem zastępczym' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.F("Plik {0}", p);' }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'src/A\.cs:1  Plik \{0\}'
    }

    It 'L.P daje trzy klucze: formy one, few i many' {
        $Source = "var a = 1;`r`nvar s = L.P(`"{0} plik`", `"{0} pliki`", `"{0} plików`", n);"
        $Root = New-TestTree -Files @{ 'src\A.cs' = $Source }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Brak tłumaczenia \(3\)'
        $Result.Text | Should -Match '(?m)^  src/A\.cs:2  \{0\} plik$'
        $Result.Text | Should -Match '(?m)^  src/A\.cs:2  \{0\} pliki$'
        $Result.Text | Should -Match '(?m)^  src/A\.cs:2  \{0\} plików$'

        $Translated = New-TestTree -Files @{ 'src\A.cs' = $Source } -Translations '{"language":"en","entries":[{"pl":"{0} plik","en":"{0} file"},{"pl":"{0} pliki","en":"{0} files"},{"pl":"{0} plików","en":"{0} files"}]}'
        (Invoke-Report -Root $Translated).Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It 'rozkodowuje sekwencje ucieczki C#' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("a \"b\"");' }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'A\.cs:1  a "b"'
    }

    It 'rozkodowuje \uXXXX, \t, \0, \'' i \\ w literale C#' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("\u0141\t\0\'' \\ \a\b\f\v");' }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match ([regex]::Escape('A.cs:1  Ł\t' + [char]0 + "' \ " + [char]7 + [char]8 + [char]12 + [char]11))
    }

    It 'klucze są porównywane z uwzględnieniem wielkości liter' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var a = L.T("Wyślij"); var b = L.T("stary");' } -Translations '{"language":"en","entries":[{"pl":"wyślij","en":"send"},{"pl":"Stary","en":"Old"},{"pl":"Stary","en":"Old2"},{"pl":"STARY","en":"OLD"}]}'
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 3'
        $Result.Text | Should -Match 'A\.cs:1  Wyślij'
        $Result.Text | Should -Match 'A\.cs:1  stary'
        $Result.Text | Should -Match '(?m)^  STARY$'
    }

    It 'ignoruje wywołania w komentarzach C# i zachowuje numery linii' {
        $Source = "/// <summary>np. L.T(`"Z komentarza`")</summary>`n// L.T(`"Liniowy`")`n/* L.T(`"Blokowy`")`n   L.T(`"Blokowy2`") */`nvar s = L.T(`"Prawdziwy`"); var u = `"http://x`"; var c = '`"'; var t = L.T(`"Po url`");"
        $Root = New-TestTree -Files @{ 'src\A.cs' = $Source }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 0'
        $Result.Text | Should -Match 'A\.cs:5  Prawdziwy'
        $Result.Text | Should -Match 'A\.cs:5  Po url'
        $Result.Text | Should -Not -Match 'komentarza|Liniowy|Blokowy'
    }

    It 'ignoruje {l:T} w komentarzach XAML' {
        $Root = New-TestTree -Files @{ 'src\V.xaml' = "<!-- {l:T 'Zakomentowany'}`n -->`n<Button Content=`"{l:T 'Żywy'}`" />" }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
        $Result.Text | Should -Match 'V\.xaml:3  Żywy'
    }

    It 'czyta plik źródłowy zapisany z BOM' {
        $Root = New-TestTree
        $Path = Join-Path -Path $Root -ChildPath 'src\Bom.cs'
        [System.IO.File]::WriteAllText($Path, 'var s = L.T("Z BOM");', (New-Object -TypeName System.Text.UTF8Encoding -ArgumentList $true))
        (Invoke-Report -Root $Root).Text | Should -Match 'Bom\.cs:1  Z BOM'
    }

    It 'nieobsługiwane sekwencje \x i \U dają kod 2 z miejscem' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = "var a = 1;`nvar s = L.T(`"\U0001F600`");" }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 2
        $Result.Text | Should -Match 'src/A\.cs:2'
        $Root2 = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("a \x41");' }
        (Invoke-Report -Root $Root2).Code | Should -Be 2
    }

    It 'zły -Root i korzeń bez src dają kod 2, także z -FailOnMissing' {
        $Result = Invoke-Report -Root (Join-Path -Path $TestDrive -ChildPath 'nie-ma-takiego')
        $Result.Code | Should -Be 2
        $Empty = Join-Path -Path $TestDrive -ChildPath ([guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $Empty
        (Invoke-Report -Root $Empty -FailOnMissing).Code | Should -Be 2
    }

    It 'bez -Root szuka repo obok skryptu, niezależnie od katalogu roboczego' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Zapisz");' } -Translations '{"language":"en","entries":[{"pl":"Zapisz","en":"Save"}]}'
        $null = New-Item -ItemType Directory -Path (Join-Path -Path $Root -ChildPath 'tools\i18n') -Force
        $Copy = Join-Path -Path $Root -ChildPath 'tools\i18n\Get-MissingTranslations.ps1'
        Copy-Item -LiteralPath $script:ScriptPath -Destination $Copy
        $Other = Join-Path -Path $TestDrive -ChildPath ([guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path $Other
        $Result = Invoke-Report -ScriptPath $Copy -WorkDirectory $Other
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }
    It 'rozkodowuje encje i apostrof w XAML' {
        $Root = New-TestTree -Files @{ 'src\V.xaml' = "<Button Content=`"{l:T 'Zapisz &amp; zamknij'}`" />`r`n<TextBlock Text=`"{l:T 'Nie \'tak\''}`" />" }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'src/V\.xaml:1  Zapisz & zamknij'
        $Result.Text | Should -Match "src/V\.xaml:2  Nie 'tak'"
    }

    It 'rozkodowuje &lt;, &#N; i \\ w XAML' {
        $Root = New-TestTree -Files @{ 'src\V.xaml' = "<Button Content=`"{l:T 'a &lt;b&gt; &#65;&#x42; \\ c'}`" />" }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match ([regex]::Escape('V.xaml:1  a <b> AB \ c'))
    }

    It 'wpis bez źródła jest nieużywany' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Zapisz");' } -Translations '{"language":"en","entries":[{"pl":"Zapisz","en":"Save"},{"pl":"Stary","en":"Old"}]}'
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Nieużywane tłumaczenia \(1\)'
        $Result.Text | Should -Match '(?m)^  Stary$'
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 1'
    }

    It 'ten sam brak w dwóch plikach jest liczony raz, z pierwszym miejscem' {
        $Root = New-TestTree -Files @{
            'src\B.cs'   = 'var s = L.T("Wspólny");'
            'src\A.cs'   = 'var s = L.T("Wspólny");'
            'src\V.xaml' = "{l:T 'Wspólny'}"
        }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
        $Result.Text | Should -Match 'src/A\.cs:1  Wspólny'
        $Result.Text | Should -Not -Match 'B\.cs'
    }

    It 'pomija obj, bin i definicję L.cs' {
        $Root = New-TestTree -Files @{
            'src\P\obj\G.cs'                              = 'var s = L.T("Obj");'
            'src\P\bin\G.cs'                              = 'var s = L.T("Bin");'
            'src\DSOptimizer.Core\Localization\L.cs'      = 'var s = L.T("Definicja");'
            'src\DSOptimizer.App\Gui\TExtension.cs'       = 'return L.T(Text);'
            'src\P\X.cs'                                  = 'var s = xL.T("Obce"); var t = a.L.T("Obce2");'
        }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It '-FailOnMissing daje kod 1 przy braku, a 0 bez braków' {
        $Missing = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Zapisz");' }
        (Invoke-Report -Root $Missing -FailOnMissing).Code | Should -Be 1
        (Invoke-Report -Root $Missing).Code | Should -Be 0

        $Clean = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Zapisz");' } -Translations '{"language":"en","entries":[{"pl":"Zapisz","en":"Save"}]}'
        (Invoke-Report -Root $Clean -FailOnMissing).Code | Should -Be 0
    }

    It 'nieprawidłowy JSON tłumaczeń daje kod 2' {
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Zapisz");' } -Translations '{ to nie jest json'
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 2
    }

    It 'teksty pozycji katalogu: przetłumaczony tytuł nie jest brakiem, nieprzetłumaczona uwaga jest, z miejscem pliku i pola' {
        $Catalog = '[{"id":"x.y","kind":"tweak","title":"Tytuł pozycji","summary":"Opis.","description":"Szczegóły.","warnings":["Uwaga bez tłumaczenia."],"script":{"apply":["throw ''Komunikat skryptu''"]}}]'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"Tytuł pozycji","en":"Item title"},{"pl":"Opis.","en":"Summary."},{"pl":"Szczegóły.","en":"Details."}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\x.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Brak tłumaczenia \(1\)'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/x\.json#x\.y\.warnings  Uwaga bez tłumaczenia\.$'
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
        $Result.Text | Should -Not -Match 'Komunikat skryptu'
    }

    It 'katalog: brakujące title, summary i description mają własne miejsca, usunięte pole benefit nie jest czytane' {
        $Catalog = '[{"id":"a.b","title":"T","summary":"S","benefit":"B","description":"D","warnings":[]},{"id":"a.c","title":"T2","summary":"S2","description":"D2"}]'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\a.json' = $Catalog }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 6, nieużywane: 0'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/a\.json#a\.b\.title  T$'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/a\.json#a\.b\.summary  S$'
        $Result.Text | Should -Not -Match 'benefit'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/a\.json#a\.b\.description  D$'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/a\.json#a\.c\.description  D2$'
    }

    It 'katalog: każda uwaga z notes jest zbierana' {
        $Catalog = '[{"id":"a.b","title":"T","summary":"S","description":"","warnings":[],"notes":["Uwaga pierwsza.","Uwaga druga."],"organizationNotice":"edge"}]'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"T","en":"T1"},{"pl":"S","en":"S1"},{"pl":"Uwaga pierwsza.","en":"First note."}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\a.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/a\.json#a\.b\.notes  Uwaga druga\.$'
    }

    It 'apps.json: summary i warning są zbierane, title nie' {
        $Apps = '{"entries":[{"id":"install.vlc","wingetId":"VideoLAN.VLC","title":"VLC bez tłumaczenia","summary":"Odtwarzacz.","warning":"Uwaga listy.","category":"multimedia","source":"https://x"}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\apps.json' = $Apps }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 0'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/apps\.json#install\.vlc\.summary  Odtwarzacz\.$'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/apps\.json#install\.vlc\.warning  Uwaga listy\.$'
        $Result.Text | Should -Not -Match 'VLC bez tłumaczenia'
    }

    It 'apps-bloat.json: summary i warning wpisów oraz reason listy chronionej, bez source' {
        $Bloat = '{"entries":[{"id":"ms.a","group":"microsoft","suggested":true,"summary":"Opis A.","warning":"Ostrzeżenie A.","source":"Źródło A"}],"protected":[{"id":"ms.calc","reason":"Powód chroniony."}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\apps-bloat.json' = $Bloat }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 3, nieużywane: 0'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/apps-bloat\.json#ms\.a\.summary  Opis A\.$'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/apps-bloat\.json#ms\.a\.warning  Ostrzeżenie A\.$'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/apps-bloat\.json#ms\.calc\.reason  Powód chroniony\.$'
        $Result.Text | Should -Not -Match 'Źródło A'
    }

    It 'autostart-known.json: summary wpisów, bez source, match i id' {
        $Known = '{"entries":[{"id":"steam","match":{"file":"steam.exe","folders":["%ProgramFiles(x86)%\\Steam\\"],"publishers":["Valve Corporation"],"valueName":"Steam"},"verdict":"can-disable","summary":"Klient Steam.","source":["https://x","Źródło B"],"confirmed":true},{"id":"av","match":{"file":"avp.exe","folders":["%ProgramFiles%\\*"],"publishers":["Wydawca Ż"]},"verdict":"protected","summary":"Antywirus.","source":["https://y"],"confirmed":false}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\autostart-known.json' = $Known }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 0'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/autostart-known\.json#steam\.summary  Klient Steam\.$'
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/autostart-known\.json#av\.summary  Antywirus\.$'
        $Result.Text | Should -Not -Match 'Źródło B|Wydawca Ż|steam\.exe'
    }

    It 'wpis tabeli danych bez użycia w katalogu jest nieużywany' {
        $Catalog = '[{"id":"x.y","title":"Tytuł","summary":"Opis.","description":"D","warnings":[]}]'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"Tytuł","en":"Title"},{"pl":"Opis.","en":"Summary."},{"pl":"D","en":"D"},{"pl":"Usunięta pozycja","en":"Removed item"}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\x.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Nieużywane tłumaczenia \(1\)'
        $Result.Text | Should -Match '(?m)^  Usunięta pozycja$'
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 1'
    }

    It 'tekst z kodu i z katalogu liczy się raz, z miejscem w kodzie' {
        $Catalog = '[{"id":"x.y","title":"Wspólny","summary":"S","description":"D"}]'
        $Translations = '{"language":"en","entries":[{"pl":"S","en":"S"},{"pl":"D","en":"D"}]}'
        $Root = New-TestTree -Files @{ 'src\A.cs' = 'var s = L.T("Wspólny");'; 'src\DSOptimizer.Catalog\catalog\x.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
        $Result.Text | Should -Match 'src/A\.cs:1  Wspólny'
    }

    It 'skrypty katalogu: literał Get-DsoText bez tłumaczenia jest brakiem z miejscem pola skryptu' {
        $Catalog = '[{"id":"x","title":"T","summary":"S","description":"D","script":{"apply":["Write-Output (Get-DsoText ''Gotowe.'')","throw (Get-DsoText ''Plik ''''{0}'''' zajęty.'' $p)"],"detect":"Get-DsoText ''Przetłumaczony'' 1","undo":["Write-Output ''Zwykły napis''"]}}]'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"T","en":"T"},{"pl":"S","en":"S"},{"pl":"D","en":"D"},{"pl":"Przetłumaczony","en":"Translated"}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\x.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/x\.json#x\.script\.apply  Gotowe\.$'
        $Result.Text | Should -Match "(?m)^  src/DSOptimizer\.Catalog/catalog/x\.json#x\.script\.apply  Plik '\{0\}' zajęty\.$"
        $Result.Text | Should -Not -Match 'Zwykły napis'
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 0'
    }

    It 'dane: wartość localized bez tłumaczenia jest brakiem' {
        $Catalog = '[{"id":"x.y","title":"T","summary":"S","description":"D","registry":[{"path":"HKLM\\SOFTWARE\\X","name":"MUIVerb","type":"String","value":"Nazwa menu","original":"<RemoveEntry>","localized":true},{"path":"HKLM\\SOFTWARE\\X","name":"Cmd","type":"String","value":"cmd.exe /c polecenie","original":"<RemoveEntry>"},{"path":"HKLM\\SOFTWARE\\X","name":"Flaga","type":"String","value":"Wyłączone","original":"<RemoveEntry>","localized":false}]}]'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"T","en":"T"},{"pl":"S","en":"S"},{"pl":"D","en":"D"}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\x.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match '(?m)^  src/DSOptimizer\.Catalog/catalog/x\.json#x\.y\.registry\.value  Nazwa menu$'
        $Result.Text | Should -Not -Match 'polecenie'
        $Result.Text | Should -Not -Match 'Wyłączone'
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
    }

    It 'dane: przetłumaczona wartość localized nie jest brakiem ani nieużywanym wpisem' {
        $Catalog = '[{"id":"x.y","title":"T","summary":"S","description":"D","registry":[{"path":"HKLM\\SOFTWARE\\X","name":"MUIVerb","type":"String","value":"Nazwa menu","original":"<RemoveEntry>","localized":true}]}]'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"T","en":"T"},{"pl":"S","en":"S"},{"pl":"D","en":"D"},{"pl":"Nazwa menu","en":"Menu name"}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\x.json' = $Catalog } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It 'apps.json i apps-bloat.json: skrypty nie są czytane' {
        $Apps = '{"entries":[{"id":"install.a","summary":"S","script":{"apply":["Get-DsoText ''Brak w raporcie''"]}}]}'
        $Translations = '{"language":"en","data":true,"entries":[{"pl":"S","en":"S"}]}'
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\apps.json' = $Apps } -Translations $Translations
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It 'nieprawidłowy JSON pliku katalogu daje kod 2' {
        $Root = New-TestTree -Files @{ 'src\DSOptimizer.Catalog\catalog\x.json' = '[{ zly' }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 2
        $Result.Text | Should -Match 'x\.json'
    }

    It 'docs: brak angielskiego pliku jest brakiem' {
        $Root = New-TestTree -Files @{ 'docs\tweaks\b.md' = "# b`n"; 'docs\tweaks\a.md' = "# a`n"; 'docs\apps\README.md' = "# apps`n" }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match '(?m)^Dokumentacja bez aktualnego tłumaczenia \(3\)$'
        $Result.Text | Should -Match '(?m)^  docs/apps/README\.md  brak\n  docs/tweaks/a\.md  brak\n  docs/tweaks/b\.md  brak$'
        $Result.Text | Should -Match 'Braki: 3, nieużywane: 0'
        $Result.Text.IndexOf('Brak tłumaczenia (') | Should -BeLessThan $Result.Text.IndexOf('Dokumentacja bez aktualnego')
        $Result.Text.IndexOf('Dokumentacja bez aktualnego') | Should -BeLessThan $Result.Text.IndexOf('Nieużywane tłumaczenia (')
    }

    It 'docs: aktualny odcisk nie jest brakiem' {
        $Polish = "# a – Tytuł`r`n`r`nTreść.`r`n"
        $English = (Get-DocsStamp -Source 'docs\tweaks\a.md' -Text $Polish) + "`r`n`r`n# a – Title`r`n"
        $Root = New-TestTree -Files @{ 'docs\tweaks\a.md' = $Polish; 'docs\en\tweaks\a.md' = $English }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Dokumentacja bez aktualnego tłumaczenia \(0\)'
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It 'docs: zmieniony polski dokument jest nieaktualny' {
        $English = (Get-DocsStamp -Source 'docs\prep\README.md' -Text "# Stara treść`n") + "`n`n# Old text`n"
        $Root = New-TestTree -Files @{ 'docs\prep\README.md' = "# Nowa treść`n"; 'docs\en\prep\README.md' = $English }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match '(?m)^  docs/prep/README\.md  nieaktualne$'
        $Result.Text | Should -Match 'Braki: 1, nieużywane: 0'
    }

    It 'docs: pierwsza linia bez odcisku jest nieaktualna' {
        $Polish = "# a`n"
        $Stamp = Get-DocsStamp -Source 'docs\tweaks\a.md' -Text $Polish
        $Root = New-TestTree -Files @{
            'docs\tweaks\a.md'    = $Polish
            'docs\en\tweaks\a.md' = "# a – Title`n$Stamp`n"
            'docs\tweaks\b.md'    = $Polish
            'docs\en\tweaks\b.md' = "$Stamp`n`n# b`n"
        }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match '(?m)^  docs/tweaks/a\.md  nieaktualne$'
        $Result.Text | Should -Match '(?m)^  docs/tweaks/b\.md  nieaktualne$'
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 0'
    }

    It 'docs: sierota w docs/en jest nieużywana' {
        $Root = New-TestTree -Files @{
            'docs\en\tweaks\usuniety.md' = "# usuniety`n"
            'docs\en\zrodla\x.md'        = "# x`n"
            'docs\zrodla\x.md'           = "# x`n"
        }
        $Result = Invoke-Report -Root $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'Nieużywane tłumaczenia \(2\)'
        $Result.Text | Should -Match '(?m)^  docs/en/tweaks/usuniety\.md$'
        $Result.Text | Should -Match '(?m)^  docs/en/zrodla/x\.md$'
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 2'
    }

    It 'docs: docs/autostart jest w raporcie dokumentacji' {
        $Polish = "# Autostart`n"
        $Root = New-TestTree -Files @{
            'docs\autostart\README.md'    = $Polish
            'docs\autostart\inny.md'      = "# Inny`n"
            'docs\en\autostart\inny.md'   = (Get-DocsStamp -Source 'docs\autostart\inny.md' -Text "# Stary`n") + "`n`n# Other`n"
            'docs\en\autostart\sierota.md' = "# Orphan`n"
        }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match '(?m)^  docs/autostart/README\.md  brak$'
        $Result.Text | Should -Match '(?m)^  docs/autostart/inny\.md  nieaktualne$'
        $Result.Text | Should -Match '(?m)^  docs/en/autostart/sierota\.md$'
        $Result.Text | Should -Match 'Braki: 2, nieużywane: 1'

        $Fixed = New-TestTree -Files @{
            'docs\autostart\README.md'    = $Polish
            'docs\en\autostart\README.md' = (Get-DocsStamp -Source 'docs\autostart\README.md' -Text $Polish) + "`n`n# Startup apps`n"
        }
        (Invoke-Report -Root $Fixed).Text | Should -Match 'Braki: 0, nieużywane: 0'
    }

    It 'docs: -FailOnMissing daje 1 przy samym braku dokumentu' {
        $Root = New-TestTree -Files @{ 'docs\tweaks\a.md' = "# a`n" }
        (Invoke-Report -Root $Root -FailOnMissing).Code | Should -Be 1
        (Invoke-Report -Root $Root).Code | Should -Be 0
    }

    It 'docs: podkatalog docs/tweaks/x/ nie jest czytany' {
        $Root = New-TestTree -Files @{ 'docs\tweaks\x\a.md' = "# a`n"; 'docs\apps\x\b.md' = "# b`n" }
        $Result = Invoke-Report -Root $Root
        $Result.Text | Should -Match 'Dokumentacja bez aktualnego tłumaczenia \(0\)'
        $Result.Text | Should -Match 'Braki: 0, nieużywane: 0'
    }
}
