#Requires -Version 5.1
<#
    Testy tools\brand\Build-InstallIcons.ps1 (Pester 5+, Windows PowerShell 5.1).

    Instrukcja uruchomienia (z katalogu repo):
        Invoke-Pester -Path tools/brand/tests

    Opis działania:
        Każdy test rysuje w TestDrive małe pliki źródłowe PNG, pisze do nich listę install-icons.json i uruchamia skrypt w osobnym
        procesie powershell.exe (kod wyjścia z $LASTEXITCODE). Wynik odczytuje z zapisanych plików. Ikon programu test nie rusza.
#>

BeforeAll {
    Add-Type -AssemblyName PresentationCore, WindowsBase
    $script:ScriptPath = [System.IO.Path]::GetFullPath((Join-Path -Path $PSScriptRoot -ChildPath '..\Build-InstallIcons.ps1'))
    $script:Utf8NoBom = New-Object -TypeName System.Text.UTF8Encoding -ArgumentList $false

    # Prostokąt w kolorze Color (B, G, R, A) na przezroczystym płótnie; Round = koło wpisane w prostokąt, Hole = prostokąt bez koła w środku.
    function script:New-SourcePng {
        param([string]$Path, [int]$Canvas, [int]$X, [int]$Y, [int]$Width, [int]$Height, [byte[]]$Color, [switch]$Round, [switch]$Hole)

        $Pixels = New-Object -TypeName 'byte[]' -ArgumentList ($Canvas * $Canvas * 4)
        for ($Row = $Y; $Row -lt $Y + $Height; $Row++) {
            for ($Column = $X; $Column -lt $X + $Width; $Column++) {
                if ($Round -or $Hole) {
                    $Dx = ($Column + 0.5 - $X - $Width / 2) / ($Width / 2)
                    $Dy = ($Row + 0.5 - $Y - $Height / 2) / ($Height / 2)
                    $Distance = ($Dx * $Dx) + ($Dy * $Dy)
                    if (($Round -and $Distance -gt 1) -or ($Hole -and $Distance -lt 0.6)) { continue }
                }
                [Array]::Copy($Color, 0, $Pixels, (($Row * $Canvas) + $Column) * 4, 4)
            }
        }

        $Bitmap = [System.Windows.Media.Imaging.BitmapSource]::Create($Canvas, $Canvas, 96, 96, [System.Windows.Media.PixelFormats]::Bgra32, $null, $Pixels, $Canvas * 4)
        $Encoder = New-Object -TypeName System.Windows.Media.Imaging.PngBitmapEncoder
        $Encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($Bitmap))
        $null = New-Item -ItemType Directory -Path (Split-Path -Path $Path -Parent) -Force
        $Stream = [System.IO.File]::Create($Path)
        try { $Encoder.Save($Stream) } finally { $Stream.Dispose() }
    }

    function script:Read-Png {
        param([string]$Path)

        $Frame = [System.Windows.Media.Imaging.BitmapDecoder]::Create(
            (New-Object -TypeName System.IO.MemoryStream -ArgumentList (, [System.IO.File]::ReadAllBytes($Path))),
            [System.Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat, [System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad).Frames[0]
        $Bitmap = New-Object -TypeName System.Windows.Media.Imaging.FormatConvertedBitmap -ArgumentList $Frame, ([System.Windows.Media.PixelFormats]::Bgra32), $null, 0
        $Pixels = New-Object -TypeName 'byte[]' -ArgumentList ($Bitmap.PixelWidth * $Bitmap.PixelHeight * 4)
        $Bitmap.CopyPixels($Pixels, $Bitmap.PixelWidth * 4, 0)

        $Left = $Bitmap.PixelWidth; $Top = $Bitmap.PixelHeight; $Right = -1; $Bottom = -1
        for ($Row = 0; $Row -lt $Bitmap.PixelHeight; $Row++) {
            for ($Column = 0; $Column -lt $Bitmap.PixelWidth; $Column++) {
                if ($Pixels[((($Row * $Bitmap.PixelWidth) + $Column) * 4) + 3] -gt 25) {
                    $Left = [Math]::Min($Left, $Column); $Right = [Math]::Max($Right, $Column)
                    $Top = [Math]::Min($Top, $Row); $Bottom = [Math]::Max($Bottom, $Row)
                }
            }
        }
        return [pscustomobject]@{
            Width = $Bitmap.PixelWidth; Height = $Bitmap.PixelHeight
            MarkWidth = $Right - $Left + 1; MarkHeight = $Bottom - $Top + 1; Left = $Left; Top = $Top
        }
    }

    function script:New-IconSet {
        param([object[]]$Entries)

        $Root = Join-Path -Path $TestDrive -ChildPath ([guid]::NewGuid().ToString('N'))
        $null = New-Item -ItemType Directory -Path (Join-Path -Path $Root -ChildPath 'src') -Force
        [System.IO.File]::WriteAllText((Join-Path -Path $Root -ChildPath 'icons.json'), (ConvertTo-Json -InputObject $Entries -Depth 4), $script:Utf8NoBom)
        return $Root
    }

    function script:Invoke-Build {
        param([string]$Root, [string]$Extra = '')

        $Command = "[Console]::OutputEncoding = [System.Text.Encoding]::UTF8; & '$script:ScriptPath' -SourceDirectory '$Root\src' -OutDirectory '$Root\out' -MapPath '$Root\icons.json' $Extra; exit `$LASTEXITCODE"
        $Previous = [Console]::OutputEncoding
        [Console]::OutputEncoding = [System.Text.Encoding]::UTF8
        try {
            $Lines = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -Command $Command)
            $Code = $LASTEXITCODE
        }
        finally {
            [Console]::OutputEncoding = $Previous
        }
        return [pscustomobject]@{ Text = ($Lines -join "`n"); Code = $Code }
    }

    function script:New-Entry {
        param([string]$Name, [string]$Asset)

        $Entry = [ordered]@{ id = "install.$Name"; source = 'vm'; file = "$Name.png"; origin = "$Name 1.0" }
        if ($Asset) { $Entry['asset'] = $Asset }
        return $Entry
    }

    $script:Blue = [byte[]](200, 90, 20, 255)
    $script:Navy = [byte[]](60, 15, 5, 255)
    $script:White = [byte[]](255, 255, 255, 255)
}

Describe 'Rozmiar znaku na płótnie 64×64' {
    It 'szeroki znak zachowuje proporcje: 256×96 → 64×24, wyśrodkowany' {
        $Root = New-IconSet @((New-Entry 'wide'))
        New-SourcePng "$Root\src\wide.png" 300 20 100 256 96 $script:Blue
        (Invoke-Build $Root).Code | Should -Be 0
        $Icon = Read-Png "$Root\out\wide.png"
        "$($Icon.Width)x$($Icon.Height)" | Should -Be '64x64'
        "$($Icon.MarkWidth)x$($Icon.MarkHeight)" | Should -Be '64x24'
        "$($Icon.Left),$($Icon.Top)" | Should -Be '0,20'
    }

    It 'pełny kafel dostaje 56 px, żeby nie wyglądał na większy od okrągłych znaków' {
        $Root = New-IconSet @((New-Entry 'tile'))
        New-SourcePng "$Root\src\tile.png" 256 0 0 256 256 $script:Blue
        (Invoke-Build $Root).Code | Should -Be 0
        $Icon = Read-Png "$Root\out\tile.png"
        "$($Icon.MarkWidth)x$($Icon.MarkHeight)" | Should -Be '56x56'
        "$($Icon.Left),$($Icon.Top)" | Should -Be '4,4'
    }

    It 'kafel z wyciętym środkiem to dalej kafel: 56 px' {
        $Root = New-IconSet @((New-Entry 'hole'))
        New-SourcePng "$Root\src\hole.png" 256 0 0 256 256 $script:Blue -Hole
        (Invoke-Build $Root).Code | Should -Be 0
        $Icon = Read-Png "$Root\out\hole.png"
        "$($Icon.MarkWidth)x$($Icon.MarkHeight)" | Should -Be '56x56'
    }

    It 'koło z przezroczystym marginesem wypełnia całe 64 px' {
        $Root = New-IconSet @((New-Entry 'disc'))
        New-SourcePng "$Root\src\disc.png" 256 40 40 128 128 $script:Blue -Round
        (Invoke-Build $Root).Code | Should -Be 0
        $Icon = Read-Png "$Root\out\disc.png"
        "$($Icon.MarkWidth)x$($Icon.MarkHeight)" | Should -Be '64x64'
    }

    It 'źródło mniejsze niż wynik = ostrzeżenie, bo ikona byłaby rozmyta' {
        $Root = New-IconSet @((New-Entry 'small'))
        New-SourcePng "$Root\src\small.png" 48 0 0 32 32 $script:Blue -Round
        $Result = Invoke-Build $Root
        $Result.Code | Should -Be 0
        $Result.Text | Should -Match 'install\.small.*32'
    }
}

Describe 'Podkładki i lista' {
    It 'ciemny znak dostaje podkładkę w ciemnym motywie, biały w jasnym, niebieski żadnej' {
        # „net” = fiolet .NET #512BD4: kontrast 2,05:1 z tłem ciemnego motywu, za słaby dla cienkiego napisu.
        $Root = New-IconSet @((New-Entry 'navy'), (New-Entry 'white'), (New-Entry 'blue'), (New-Entry 'net'))
        New-SourcePng "$Root\src\net.png" 128 0 0 128 128 ([byte[]](212, 43, 81, 255)) -Round
        New-SourcePng "$Root\src\navy.png" 128 0 0 128 128 $script:Navy -Round
        New-SourcePng "$Root\src\white.png" 128 0 0 128 128 $script:White -Round
        New-SourcePng "$Root\src\blue.png" 128 0 0 128 128 $script:Blue -Round
        (Invoke-Build $Root).Code | Should -Be 0
        @([System.IO.File]::ReadAllLines("$Root\out\plates.txt") | Where-Object { $_ -and -not $_.StartsWith('#') }) | Should -Be @('navy dark', 'net dark', 'white light')
    }

    It 'pozycje ze wspólną ikoną dają jeden plik, a „none” żadnego' {
        $Root = New-IconSet @(
            [ordered]@{ id = 'install.net-8'; source = 'vm'; file = 'net.png'; origin = 'net 1'; asset = 'net' },
            [ordered]@{ id = 'install.net-9'; source = 'vm'; file = 'net.png'; origin = 'net 1'; asset = 'net' },
            [ordered]@{ id = 'install.brak'; source = 'none' })
        New-SourcePng "$Root\src\net.png" 128 0 0 128 128 $script:Blue
        (Invoke-Build $Root).Code | Should -Be 0
        @(Get-ChildItem -Path "$Root\out" -Filter *.png | ForEach-Object { $_.Name }) | Should -Be @('net.png')
    }

    It 'plik spoza listy znika przy budowaniu' {
        $Root = New-IconSet @((New-Entry 'disc'))
        New-SourcePng "$Root\src\disc.png" 128 0 0 128 128 $script:Blue -Round
        New-SourcePng "$Root\out\stary.png" 64 0 0 64 64 $script:Blue
        (Invoke-Build $Root).Code | Should -Be 0
        Test-Path "$Root\out\stary.png" | Should -BeFalse
    }

    It 'brak pliku źródłowego = kod 2 i żadnych zmian' {
        $Root = New-IconSet @((New-Entry 'disc'), (New-Entry 'nie-ma'))
        New-SourcePng "$Root\src\disc.png" 128 0 0 128 128 $script:Blue -Round
        $Result = Invoke-Build $Root
        $Result.Code | Should -Be 2
        Test-Path "$Root\out\disc.png" | Should -BeFalse
    }

    It 'Dashboard Icons bez commitu = kod 2' {
        $Root = New-IconSet @([ordered]@{ id = 'install.disc'; source = 'dashboard-icons'; file = 'disc.png'; origin = 'png/disc.png' })
        New-SourcePng "$Root\src\disc.png" 128 0 0 128 128 $script:Blue -Round
        (Invoke-Build $Root).Code | Should -Be 2
    }
}

Describe '-Check' {
    BeforeEach {
        $script:Root = New-IconSet @((New-Entry 'disc'))
        New-SourcePng "$script:Root\src\disc.png" 128 0 0 128 128 $script:Navy -Round
        $null = Invoke-Build $script:Root
    }

    It 'zgodne pliki = kod 0' {
        (Invoke-Build $script:Root '-Check').Code | Should -Be 0
    }

    It 'zmieniona ikona = kod 1, plik zostaje bez zmian' {
        New-SourcePng "$script:Root\out\disc.png" 64 0 0 64 64 $script:Blue
        $Before = (Get-FileHash "$script:Root\out\disc.png").Hash
        (Invoke-Build $script:Root '-Check').Code | Should -Be 1
        (Get-FileHash "$script:Root\out\disc.png").Hash | Should -Be $Before
    }

    It 'plik spoza listy = kod 1' {
        New-SourcePng "$script:Root\out\obcy.png" 64 0 0 64 64 $script:Blue
        (Invoke-Build $script:Root '-Check').Code | Should -Be 1
    }

    It 'zmienione podkładki = kod 1' {
        [System.IO.File]::WriteAllText("$script:Root\out\plates.txt", "disc light`n", $script:Utf8NoBom)
        (Invoke-Build $script:Root '-Check').Code | Should -Be 1
    }
}
