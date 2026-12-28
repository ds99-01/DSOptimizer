using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DSOptimizer.App.Gui;

/// <summary>
/// Ikony programów z listy <c>apps.json</c>: zasoby <c>Assets/AppIcons/&lt;nazwa&gt;.png</c> w exe (64×64, z
/// <c>tools/brand/Build-InstallIcons.ps1</c>; źródła w <c>tools/brand/install-icons.json</c>). Program żadnej ikony nie pobiera.
/// Brak pliku nie jest błędem: wiersz pokazuje wtedy literę.
/// </summary>
internal static class AppIcons
{
    /// <summary>Podkładka pod znak, który ginie na ciemnym tle; w jasnym motywie przezroczysta.</summary>
    public const string PlateOnDarkBrushKey = "AppIconPlateOnDarkBrush";

    /// <summary>Podkładka pod znak, który ginie na jasnym tle; w ciemnym motywie przezroczysta.</summary>
    public const string PlateOnLightBrushKey = "AppIconPlateOnLightBrush";

    private const string EntryPrefix = "install.";
    private const string Folder = "/DSOptimizer;component/Assets/AppIcons/";

    // Wszystkie wersje .NET mają jedną ikonę (pole „asset” w install-icons.json).
    private const string DotNetPrefix = "dotnet-desktop-";
    private const string DotNetAsset = "dotnet";

    private static readonly Color PlateOnDark = Color.FromRgb(0xF3, 0xF3, 0xF3);
    private static readonly Color PlateOnLight = Color.FromRgb(0x2B, 0x30, 0x35);

    private static readonly ConcurrentDictionary<string, ImageSource?> Cache = new(StringComparer.Ordinal);
    private static readonly Lazy<HashSet<string>> Plates = new(ReadPlates);

    /// <summary>Ikona pozycji <c>install.&lt;nazwa&gt;</c> (zamrożona, wczytana raz) albo null. Id wyniku winget nigdy nie ma ikony.</summary>
    public static ImageSource? Find(string entryId)
        => AssetName(entryId) is { } name ? Cache.GetOrAdd(name, Load) : null;

    /// <summary>Znak ginie na tle motywu (<c>plates.txt</c>, reguła w skrypcie budującym ikony).</summary>
    public static bool NeedsPlate(string entryId, bool darkTheme)
        => AssetName(entryId) is { } name && Plates.Value.Contains(name + (darkTheme ? " dark" : " light"));

    /// <summary>
    /// Kolory podkładek dla tła treści. Wiersz wie tylko, na którym tle znak ginie, a pędzel drugiego motywu jest przezroczysty,
    /// więc zmiana motywu działa od razu w otwartej liście.
    /// </summary>
    public static void ApplyPlates(ResourceDictionary resources, bool darkContent)
    {
        if (resources is null)
        {
            throw new ArgumentNullException(nameof(resources));
        }

        resources[PlateOnDarkBrushKey] = Brush(darkContent ? PlateOnDark : Colors.Transparent);
        resources[PlateOnLightBrushKey] = Brush(darkContent ? Colors.Transparent : PlateOnLight);
    }

    private static string? AssetName(string entryId)
    {
        if (entryId is null || !entryId.StartsWith(EntryPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var name = entryId.Substring(EntryPrefix.Length);
        if (name.Length == 0 || !name.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-'))
        {
            return null;
        }

        return name.StartsWith(DotNetPrefix, StringComparison.Ordinal) ? DotNetAsset : name;
    }

    private static ImageSource? Load(string name)
    {
        using var stream = Open(name + ".png");
        if (stream is null)
        {
            return null;
        }

        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private static HashSet<string> ReadPlates()
    {
        var plates = new HashSet<string>(StringComparer.Ordinal);
        using var stream = Open("plates.txt");
        if (stream is null)
        {
            return plates;
        }

        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0 && line[0] != '#')
            {
                plates.Add(line.Trim());
            }
        }

        return plates;
    }

    private static Stream? Open(string file)
    {
        try
        {
            return Application.GetResourceStream(new Uri(Folder + file, UriKind.Relative))?.Stream;
        }
        catch (IOException)
        {
            // Zasobu nie ma w exe.
            return null;
        }
    }

    private static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
