#Requires -Version 5.1
<#
.SYNOPSIS
    Buduje ikony programów strony „Instalacja” (src\DSOptimizer.App\Assets\AppIcons) z plików źródłowych i listy install-icons.json.

.DESCRIPTION
    Instrukcja uruchomienia (Windows PowerShell 5.1, z katalogu repo, bez uprawnień administratora):
        .\tools\brand\Build-InstallIcons.ps1 -SourceDirectory <katalog źródeł>          # zapisuje ikony i plates.txt
        .\tools\brand\Build-InstallIcons.ps1 -SourceDirectory <katalog źródeł> -Check   # tylko porównuje

    Katalog źródeł (nie jest w repo) ma pliki z pola „file” listy:
        vm\<nazwa>.png               ikona z programu zainstalowanego na maszynie testowej
        dashboard-icons\<nazwa>.png  png/<nazwa>.png z https://github.com/homarr-labs/dashboard-icons przy commicie z pola „commit”

    Nowy program: dopisz wiersz w tools\brand\install-icons.json, dołóż plik źródłowy, uruchom skrypt i zaktualizuj tabelę
    w dokumencie o ikonach. Bez dobrego pliku wpisz "source": "none": program pokaże pierwszą literę nazwy.

    Opis działania:
        Skrypt niczego nie pobiera. Dla każdej ikony: ucina przezroczyste krawędzie (alfa do 0,1), zachowuje proporcje, zmniejsza
        do dłuższego boku 64 px uśrednianiem powierzchni i kładzie na środku płótna 64×64. Pełny kafel (obrys wypełnia ponad 85%
        swojego prostokąta, boki zbliżone) dostaje 56 px, żeby nie wyglądał na większy od okrągłych znaków.
        plates.txt: „<nazwa> dark” albo „<nazwa> light”, gdy mniej niż 30% pikseli znaku odcina się od tła tego motywu: kontrast
        co najmniej 2,5:1 z #202020 albo 2:1 z #FAFAFA. Program rysuje wtedy podkładkę. Próg na ciemnym tle jest wyższy, bo cienki
        ciemny znak (fioletowy napis .NET, 2,05:1) ginie tam mimo kontrastu 2:1. Pliki PNG spoza listy są usuwane.

    Pola listy: id; source = vm | dashboard-icons | none; file; origin (program i wersja albo ścieżka w zestawie);
        commit (tylko dashboard-icons); asset (nazwa pliku wyniku, gdy kilka pozycji ma wspólną ikonę; domyślnie id bez „install.”).

    Kod wyjścia: 0 = zapisane albo zgodne; 1 = -Check znalazł różnicę; 2 = błąd (nic nie zostało zmienione).

.PARAMETER SourceDirectory
    Katalog z plikami źródłowymi.

.PARAMETER OutDirectory
    Katalog wyniku (domyślnie src\DSOptimizer.App\Assets\AppIcons).

.PARAMETER MapPath
    Lista pozycji (domyślnie tools\brand\install-icons.json).

.PARAMETER Check
    Niczego nie zapisuje; porównuje piksele i plates.txt z tym, co powstałoby teraz.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SourceDirectory,
    [string]$OutDirectory,
    [string]$MapPath,
    [switch]$Check
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = [System.IO.Path]::GetFullPath((Join-Path -Path $PSScriptRoot -ChildPath '..\..'))
if (-not $OutDirectory) { $OutDirectory = Join-Path -Path $RepoRoot -ChildPath 'src\DSOptimizer.App\Assets\AppIcons' }
if (-not $MapPath) { $MapPath = Join-Path -Path $PSScriptRoot -ChildPath 'install-icons.json' }

Add-Type -AssemblyName PresentationCore, WindowsBase
Add-Type -ReferencedAssemblies PresentationCore, WindowsBase, System.Xaml -TypeDefinition @'
using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

public sealed class DsoIcon
{
    public const int Canvas = 64;
    private const int TileSide = 56;
    private const double TileFill = 0.85;
    private const double TileAspect = 0.9;

    public byte[] Pixels;       // BGRA, 64x64, zwykła (nieprzemnożona) alfa
    public int SourceSide;      // dłuższy bok znaku w pliku źródłowym
    public int TargetSide;

    public static byte[] ReadPixels(string path, out int width, out int height)
    {
        using (var stream = new MemoryStream(File.ReadAllBytes(path)))
        {
            var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames[0];
            var bitmap = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            width = bitmap.PixelWidth;
            height = bitmap.PixelHeight;
            var pixels = new byte[width * height * 4];
            bitmap.CopyPixels(pixels, width * 4, 0);
            return pixels;
        }
    }

    public static DsoIcon Build(string path)
    {
        int width, height;
        var source = ReadPixels(path, out width, out height);
        int left = width, top = height, right = -1, bottom = -1;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (source[((y * width) + x) * 4 + 3] > 25)
                {
                    left = Math.Min(left, x); right = Math.Max(right, x);
                    top = Math.Min(top, y); bottom = Math.Max(bottom, y);
                }
            }
        }

        if (right < 0) { throw new InvalidDataException("Pusty obraz: " + path); }

        int markWidth = right - left + 1, markHeight = bottom - top + 1;
        var longer = Math.Max(markWidth, markHeight);
        var tile = Filled(source, width, left, top, markWidth, markHeight) > TileFill * markWidth * markHeight
            && Math.Min(markWidth, markHeight) >= TileAspect * longer;
        var side = tile ? TileSide : Canvas;
        var targetWidth = Math.Max(1, (int)Math.Round((double)markWidth * side / longer, MidpointRounding.AwayFromZero));
        var targetHeight = Math.Max(1, (int)Math.Round((double)markHeight * side / longer, MidpointRounding.AwayFromZero));
        return new DsoIcon
        {
            SourceSide = longer,
            TargetSide = side,
            Pixels = Place(source, width, left, top, markWidth, markHeight, targetWidth, targetHeight),
        };
    }

    // Piksele obrysu: nieprzezroczyste i te między nimi w swoim wierszu i kolumnie (kafel z wyciętym środkiem to dalej kafel).
    private static int Filled(byte[] source, int stride, int left, int top, int markWidth, int markHeight)
    {
        var firstX = new int[markHeight]; var lastX = new int[markHeight];
        var firstY = new int[markWidth]; var lastY = new int[markWidth];
        for (var y = 0; y < markHeight; y++) { firstX[y] = markWidth; lastX[y] = -1; }
        for (var x = 0; x < markWidth; x++) { firstY[x] = markHeight; lastY[x] = -1; }
        for (var y = 0; y < markHeight; y++)
        {
            for (var x = 0; x < markWidth; x++)
            {
                if (source[(((y + top) * stride) + x + left) * 4 + 3] < 128) { continue; }
                firstX[y] = Math.Min(firstX[y], x); lastX[y] = x;
                firstY[x] = Math.Min(firstY[x], y); lastY[x] = y;
            }
        }

        var filled = 0;
        for (var y = 0; y < markHeight; y++)
        {
            for (var x = Math.Max(0, firstX[y]); x <= lastX[y]; x++)
            {
                if (y >= firstY[x] && y <= lastY[x]) { filled++; }
            }
        }

        return filled;
    }

    // Średnia ważona powierzchnią (kolory przemnożone przez alfę, więc krawędzie nie ciemnieją); ten sam wynik na każdym komputerze.
    private static byte[] Place(byte[] source, int stride, int left, int top, int markWidth, int markHeight, int targetWidth, int targetHeight)
    {
        var result = new byte[Canvas * Canvas * 4];
        int offsetX = (Canvas - targetWidth) / 2, offsetY = (Canvas - targetHeight) / 2;
        double scaleX = (double)markWidth / targetWidth, scaleY = (double)markHeight / targetHeight;
        for (var y = 0; y < targetHeight; y++)
        {
            double y0 = y * scaleY, y1 = (y + 1) * scaleY;
            for (var x = 0; x < targetWidth; x++)
            {
                double x0 = x * scaleX, x1 = (x + 1) * scaleX, blue = 0, green = 0, red = 0, alpha = 0, area = 0;
                for (var sy = (int)y0; sy < Math.Min(markHeight, (int)Math.Ceiling(y1)); sy++)
                {
                    var weightY = Math.Min(y1, sy + 1) - Math.Max(y0, sy);
                    for (var sx = (int)x0; sx < Math.Min(markWidth, (int)Math.Ceiling(x1)); sx++)
                    {
                        var weight = weightY * (Math.Min(x1, sx + 1) - Math.Max(x0, sx));
                        if (weight <= 0) { continue; }
                        var at = (((sy + top) * stride) + sx + left) * 4;
                        var covered = weight * source[at + 3];
                        blue += covered * source[at]; green += covered * source[at + 1]; red += covered * source[at + 2];
                        alpha += covered; area += weight;
                    }
                }

                if (alpha <= 0 || area <= 0) { continue; }
                var to = (((y + offsetY) * Canvas) + x + offsetX) * 4;
                result[to] = Clamp(blue / alpha); result[to + 1] = Clamp(green / alpha); result[to + 2] = Clamp(red / alpha);
                result[to + 3] = Clamp(alpha / area);
            }
        }

        return result;
    }

    private static byte Clamp(double value)
    {
        return (byte)Math.Max(0, Math.Min(255, (int)Math.Round(value, MidpointRounding.AwayFromZero)));
    }

    // Udział nieprzezroczystych pikseli (alfa od 0,5) o kontraście WCAG co najmniej contrast:1 do szarego tła motywu.
    public double VisibleShare(byte background, double contrast)
    {
        double back = Linear(background);
        int opaque = 0, visible = 0;
        for (var at = 0; at < Pixels.Length; at += 4)
        {
            if (Pixels[at + 3] < 128) { continue; }
            opaque++;
            var light = (0.2126 * Linear(Pixels[at + 2])) + (0.7152 * Linear(Pixels[at + 1])) + (0.0722 * Linear(Pixels[at]));
            if ((Math.Max(light, back) + 0.05) / (Math.Min(light, back) + 0.05) >= contrast) { visible++; }
        }

        return opaque == 0 ? 0 : (double)visible / opaque;
    }

    private static double Linear(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    public byte[] ToPng()
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(Canvas, Canvas, 96, 96, PixelFormats.Bgra32, null, Pixels, Canvas * 4)));
        using (var stream = new MemoryStream())
        {
            encoder.Save(stream);
            return stream.ToArray();
        }
    }

    public bool SameAs(string path)
    {
        int width, height;
        var other = ReadPixels(path, out width, out height);
        if (width != Canvas || height != Canvas) { return false; }
        for (var i = 0; i < other.Length; i++)
        {
            if (other[i] != Pixels[i]) { return false; }
        }

        return true;
    }
}
'@

function Get-Field {
    param([Parameter(Mandatory)][object]$Entry, [Parameter(Mandatory)][string]$Name)

    $Property = $Entry.PSObject.Properties[$Name]
    if ($null -eq $Property) { return $null }
    return [string]$Property.Value
}

# Nazwa pliku wyniku → ścieżka źródła; każdy błąd listy przerywa przed pierwszym zapisem.
function Read-IconMap {
    param([Parameter(Mandatory)][string]$Path)

    $Icons = [ordered]@{}
    $Ids = @{}
    foreach ($Entry in @(Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json | ForEach-Object { $_ })) {
        $Id = Get-Field -Entry $Entry -Name 'id'
        if ($Id -notmatch '^install\.[a-z0-9][a-z0-9-]*$') { throw "Nieprawidłowe id: '$Id'." }
        if ($Ids.ContainsKey($Id)) { throw "Powtórzone id: $Id." }
        $Ids[$Id] = $true

        $Source = Get-Field -Entry $Entry -Name 'source'
        $File = Get-Field -Entry $Entry -Name 'file'
        if ($Source -eq 'none') {
            if ($File) { throw "${Id}: 'none' nie ma pliku." }
            continue
        }
        if ($Source -notin 'vm', 'dashboard-icons') { throw "${Id}: nieznane źródło '$Source'." }
        if (-not $File -or -not (Get-Field -Entry $Entry -Name 'origin')) { throw "${Id}: brak pola file albo origin." }
        if ($Source -eq 'dashboard-icons' -and (Get-Field -Entry $Entry -Name 'commit') -notmatch '^[0-9a-f]{40}$') { throw "${Id}: brak pełnego commitu zestawu." }

        $Asset = Get-Field -Entry $Entry -Name 'asset'
        if (-not $Asset) { $Asset = $Id.Substring('install.'.Length) }
        if ($Asset -notmatch '^[a-z0-9][a-z0-9-]*$') { throw "${Id}: nieprawidłowa nazwa '$Asset'." }

        $Full = Join-Path -Path $SourceDirectory -ChildPath $File
        if (-not (Test-Path -LiteralPath $Full -PathType Leaf)) { throw "${Id}: brak pliku źródłowego $Full." }
        if ($Icons.Contains($Asset) -and $Icons[$Asset].Path -ne $Full) { throw "${Id}: ikona '$Asset' ma już inne źródło." }
        if (-not $Icons.Contains($Asset)) { $Icons[$Asset] = [pscustomobject]@{ Id = $Id; Path = $Full } }
    }
    return $Icons
}

try {
    $Icons = Read-IconMap -Path $MapPath
    $Built = [ordered]@{}
    $Plates = New-Object -TypeName System.Collections.Generic.List[string]
    foreach ($Asset in ($Icons.Keys | Sort-Object)) {
        $Icon = [DsoIcon]::Build($Icons[$Asset].Path)
        $Built[$Asset] = $Icon
        $Dark = $Icon.VisibleShare(0x20, 2.5)
        $Light = $Icon.VisibleShare(0xFA, 2.0)
        if ($Dark -lt 0.30) { $Plates.Add("$Asset dark") }
        if ($Light -lt 0.30) { $Plates.Add("$Asset light") }
        Write-Output ('{0,-22} {1} px, widoczne: ciemny {2:0.00}, jasny {3:0.00}' -f $Asset, $Icon.TargetSide, $Dark, $Light)
        if ($Icon.SourceSide -lt $Icon.TargetSide) {
            Write-Output "UWAGA: $($Icons[$Asset].Id): znak w pliku źródłowym ma tylko $($Icon.SourceSide) px, ikona będzie rozmyta."
        }
    }

    $PlatesText = "# Ikony z podkładką w ciemnym (dark) albo jasnym (light) motywie; plik zapisuje tools/brand/Build-InstallIcons.ps1`n" + (($Plates | ForEach-Object { "$_`n" }) -join '')
    $PlatesPath = Join-Path -Path $OutDirectory -ChildPath 'plates.txt'
    $Existing = @()
    if (Test-Path -LiteralPath $OutDirectory) { $Existing = @(Get-ChildItem -LiteralPath $OutDirectory -Filter '*.png' -File) }
    $Orphans = @($Existing | Where-Object { -not $Built.Contains($_.BaseName) })

    if ($Check) {
        $Differences = New-Object -TypeName System.Collections.Generic.List[string]
        foreach ($Asset in $Built.Keys) {
            $Path = Join-Path -Path $OutDirectory -ChildPath "$Asset.png"
            if (-not (Test-Path -LiteralPath $Path)) { $Differences.Add("brak $Asset.png") }
            elseif (-not $Built[$Asset].SameAs($Path)) { $Differences.Add("inna ikona: $Asset.png") }
        }
        foreach ($Orphan in $Orphans) { $Differences.Add("plik spoza listy: $($Orphan.Name)") }
        if (-not (Test-Path -LiteralPath $PlatesPath) -or [System.IO.File]::ReadAllText($PlatesPath).Replace("`r`n", "`n") -ne $PlatesText) { $Differences.Add('inne podkładki: plates.txt') }
        foreach ($Difference in $Differences) { Write-Output "Różnica: $Difference" }
        if ($Differences.Count -gt 0) { exit 1 }
        Write-Output "Zgodne: $($Built.Count) ikon."
        exit 0
    }

    $null = New-Item -ItemType Directory -Path $OutDirectory -Force
    foreach ($Asset in $Built.Keys) {
        $Path = Join-Path -Path $OutDirectory -ChildPath "$Asset.png"
        if ((Test-Path -LiteralPath $Path) -and $Built[$Asset].SameAs($Path)) { continue }
        [System.IO.File]::WriteAllBytes($Path, $Built[$Asset].ToPng())
    }
    foreach ($Orphan in $Orphans) { Remove-Item -LiteralPath $Orphan.FullName -Confirm:$false }
    [System.IO.File]::WriteAllText($PlatesPath, $PlatesText, (New-Object -TypeName System.Text.UTF8Encoding -ArgumentList $false))
    Write-Output "Zapisane: $($Built.Count) ikon w $OutDirectory."
    exit 0
}
catch {
    Write-Output "Błąd: $($_.Exception.Message)"
    exit 2
}
