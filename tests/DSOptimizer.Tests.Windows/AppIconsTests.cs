using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml.Linq;
using DSOptimizer.App.Gui;
using DSOptimizer.App.ViewModels;
using DSOptimizer.App.Views;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Install;
using Newtonsoft.Json.Linq;
using Wpf.Ui.Appearance;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Ikony programów na stronie „Instalacja”: pliki z <c>tools/brand/Build-InstallIcons.ps1</c>, zasoby w exe, podkładki i pole ikony
/// w wierszu (zawsze 30×30, nazwy programów równo w pionie, bez elementów dla czytnika ekranu).
/// </summary>
[Trait("Category", "Windows")]
public class AppIconsTests
{
    private const int Side = 64;

    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly AppsInstallCatalog Catalog = AppsInstallCatalog.Load(BuiltInCatalog.AppsInstallSource.Json);

    private static string RepoPath(params string[] parts)
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
    }

    private static string IconDirectory => RepoPath("src", "DSOptimizer.App", "Assets", "AppIcons");

    private static List<JObject> Map() => JArray.Parse(File.ReadAllText(RepoPath("tools", "brand", "install-icons.json"))).Cast<JObject>().ToList();

    private static string Asset(JObject entry) => (string?)entry["asset"] ?? ((string)entry["id"]!).Substring("install.".Length);

    private static byte[] Pixels(string path)
    {
        using var stream = File.OpenRead(path);
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        Assert.Equal((Side, Side), (frame.PixelWidth, frame.PixelHeight));
        var pixels = new byte[Side * Side * 4];
        new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, Side * 4, 0);
        return pixels;
    }

    // ---- Pliki ------------------------------------------------------------------------------------------------------------------

    /// <summary>Nowa pozycja apps.json bez wiersza w install-icons.json = czerwony test, więc nikt nie zapomni o ikonie.</summary>
    [Fact]
    public void Map_CoversEveryCatalogEntry()
        => Assert.Equal(
            Catalog.Entries.Select(entry => entry.Id).OrderBy(id => id, StringComparer.Ordinal),
            Map().Select(entry => (string)entry["id"]!).OrderBy(id => id, StringComparer.Ordinal));

    [Fact]
    public void Files_MatchMap_NoOrphans()
        => Assert.Equal(
            Map().Where(entry => (string?)entry["source"] != "none").Select(Asset).Distinct().OrderBy(name => name, StringComparer.Ordinal),
            Directory.GetFiles(IconDirectory, "*.png").Select(Path.GetFileNameWithoutExtension).OrderBy(name => name, StringComparer.Ordinal));

    [Fact]
    public void Files_AreSquareAndSmall()
    {
        var files = Directory.GetFiles(IconDirectory, "*.png");
        Assert.All(files, file =>
        {
            _ = Pixels(file);
            Assert.InRange(new FileInfo(file).Length, 1, 12 * 1024);
        });
        Assert.InRange(files.Sum(file => new FileInfo(file).Length), 1, 350 * 1024);
    }

    /// <summary>Publiczna tabela źródeł zgadza się z listą, z której powstały pliki (nota o ikonach odsyła do niej).</summary>
    [Theory]
    [InlineData("docs", "apps", "icons.md")]
    [InlineData("docs", "en", "apps", "icons.md")]
    public void Docs_ListEverySource(params string[] path)
    {
        var rows = File.ReadAllLines(RepoPath(path)).Where(line => line.StartsWith("| `install.", StringComparison.Ordinal)).ToList();
        var map = Map();
        Assert.Equal(map.Count, rows.Count);
        Assert.All(map, entry =>
        {
            var row = Assert.Single(rows, line => line.StartsWith($"| `{entry["id"]}` |", StringComparison.Ordinal));
            Assert.Equal((string?)entry["source"] == "dashboard-icons", row.Contains("Dashboard Icons"));
            Assert.Contains((string?)entry["origin"] ?? string.Empty, row, StringComparison.Ordinal);
        });
    }

    /// <summary>
    /// Wspólna skala: dłuższy bok znaku wypełnia płótno (64 px), a pełny kafel ma 56 px. Mniejszy znak wyglądałby w wierszu na skurczony.
    /// </summary>
    [Fact]
    public void Files_MarkFillsCanvas()
        => Assert.All(Directory.GetFiles(IconDirectory, "*.png"), file =>
        {
            var pixels = Pixels(file);
            var visible = Enumerable.Range(0, Side * Side).Where(i => pixels[(i * 4) + 3] > 25).ToList();
            var width = visible.Max(i => i % Side) - visible.Min(i => i % Side) + 1;
            var height = visible.Max(i => i / Side) - visible.Min(i => i / Side) + 1;
            Assert.True(Math.Max(width, height) is >= 62 or (>= 55 and <= 56), $"{Path.GetFileName(file)}: znak {width}×{height}.");
        });

    /// <summary>Reguła podkładki policzona z bajtów PNG: mniej niż 30% nieprzezroczystych pikseli o kontraście co najmniej 2,5:1 z ciemnym albo 2:1 z jasnym tłem.</summary>
    [Fact]
    public void Plates_MatchContrastRule()
    {
        foreach (var file in Directory.GetFiles(IconDirectory, "*.png"))
        {
            var id = "install." + Path.GetFileNameWithoutExtension(file);
            var pixels = Pixels(file);
            Assert.True(NeedsPlate(pixels, 0x20, 2.5) == AppIcons.NeedsPlate(id, darkTheme: true), id + " w ciemnym motywie");
            Assert.True(NeedsPlate(pixels, 0xFA, 2.0) == AppIcons.NeedsPlate(id, darkTheme: false), id + " w jasnym motywie");
        }
    }

    private static bool NeedsPlate(byte[] pixels, byte background, double contrast)
    {
        static double Linear(byte channel)
        {
            var value = channel / 255.0;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var back = Linear(background);
        var opaque = Enumerable.Range(0, Side * Side).Where(i => pixels[(i * 4) + 3] >= 128).ToList();
        var visible = opaque.Count(i =>
        {
            var light = (0.2126 * Linear(pixels[(i * 4) + 2])) + (0.7152 * Linear(pixels[(i * 4) + 1])) + (0.0722 * Linear(pixels[i * 4]));
            return (Math.Max(light, back) + 0.05) / (Math.Min(light, back) + 0.05) >= contrast;
        });
        return visible < 0.30 * opaque.Count;
    }

    // ---- Zasoby w exe -----------------------------------------------------------------------------------------------------------

    [Fact]
    public void Find_EveryMappedEntry_FrozenAndCached()
        => Assert.All(Map(), entry =>
        {
            var id = (string)entry["id"]!;
            var icon = AppIcons.Find(id);
            if ((string?)entry["source"] == "none")
            {
                Assert.Null(icon);
                return;
            }

            Assert.NotNull(icon);
            Assert.True(icon!.IsFrozen, id);
            Assert.Same(icon, AppIcons.Find(id));
        });

    [Fact]
    public void Find_DotNetVersions_ShareOneIcon()
        => Assert.Same(AppIcons.Find("install.dotnet-desktop-8"), AppIcons.Find("install.dotnet-desktop-10"));

    [Theory]
    [InlineData("install.nie-ma-takiego")]
    [InlineData("install.../../dsoptimizer")]
    [InlineData("install.")]
    [InlineData("chrome")]
    [InlineData("")]
    public void MissingIcon_NoException(string id)
    {
        Assert.Null(AppIcons.Find(id));
        Assert.False(AppIcons.NeedsPlate(id, darkTheme: true));
        Assert.False(AppIcons.NeedsPlate(id, darkTheme: false));
    }

    // ---- Wiersz -----------------------------------------------------------------------------------------------------------------

    private static InstallRowViewModel Row(InstallTarget target, bool canSelect = true, string? summary = "Opis programu.")
        => new(new InstallRow(target, IsInstalled: !canSelect, CanSelect: canSelect, Note: null), summary, new InstallCategoryOption(InstallGroup.All), () => { });

    private static InstallRowViewModel Row(string id, string? warning = null, bool canSelect = true)
        => Row(InstallTarget.FromEntry(Catalog.Find(id)!) with { Warning = warning }, canSelect);

    [Theory]
    [InlineData("7-Zip", "7")]
    [InlineData(".NET Desktop Runtime 8", "N")]
    [InlineData("foobar2000", "F")]
    [InlineData("żółw", "Ż")]
    [InlineData("--- …", "")]
    [InlineData("", "")]
    public void Monogram_FirstLetterOrDigit(string title, string expected)
        => Assert.Equal(expected, Row(new InstallTarget("winget:A.B", "A.B", title, null, null, null)).Monogram);

    /// <summary>Wynik winget nigdy nie dostaje cudzej ikony, nawet gdy nazwa zgadza się z plikiem w programie.</summary>
    [Fact]
    public void SearchResult_AlwaysMonogram()
    {
        Assert.NotNull(AppIcons.Find("install.chrome"));
        foreach (var id in new[] { "chrome", "install.chrome", "Google.Chrome" })
        {
            var row = Row(InstallTarget.FromSearch(id, "Chrome"));
            Assert.Null(row.Icon);
            Assert.False(row.HasIcon);
            Assert.False(row.UsesLibraryIcon);
            Assert.True(row.UsesMonogram);
            Assert.Equal("C", row.Monogram);
        }
    }

    [Fact]
    public void Runtimes_WithoutFile_UseLibraryIcon()
    {
        Assert.True(Row("install.vcredist-x64").UsesLibraryIcon);
        Assert.True(Row("install.temurin-jre-21").UsesLibraryIcon);
        Assert.False(Row("install.vcredist-x64").UsesMonogram);
        Assert.False(Row("install.dotnet-desktop-8").UsesLibraryIcon);
        Assert.True(Row("install.dotnet-desktop-8").HasIcon);
    }

    private static readonly string LongWarning = string.Concat(Enumerable.Repeat("Bardzo długie ostrzeżenie pozycji listy. ", 6));

    /// <summary>Wiersze każdego rodzaju: ikona, ikona z podkładką, monogram, znak biblioteki; z ostrzeżeniem i bez, zainstalowany i nie.</summary>
    private static List<InstallRowViewModel> SampleRows()
    {
        // Pozycja listy bez pliku ikony (dziś każdy program z listy ją ma, ale nowa może wejść z literą).
        var noIcon = InstallTarget.FromEntry(Catalog.Find("install.chrome")!) with { Id = "install.bez-ikony", Warning = null };
        return new[] { "install.chrome", "install.7zip", "install.teamviewer", "install.vcredist-x64" }
            .SelectMany(id => new[] { Row(id), Row(id, LongWarning), Row(id, canSelect: false) })
            .Concat(new[] { Row(noIcon), Row(noIcon with { Warning = LongWarning }), Row(noIcon, canSelect: false) })
            .Append(Row(InstallTarget.FromSearch("Test.Program", "Program z winget"), summary: null))
            .ToList();
    }

    [Fact]
    public void Row_IconFieldIsAlwaysSameSize() => MainViewModelTests.RunOnSta(() =>
    {
        var list = LoadList(SampleRows());
        var fields = Items(list).Select(item => (Item: item, Field: Named(item, "IconField"), Title: Descendants(item).OfType<TextBlock>().First())).ToList();

        Assert.All(fields, row => Assert.Equal(new Size(30, 30), row.Field.RenderSize));
        Assert.Single(fields.Select(row => Math.Round(row.Field.TranslatePoint(default, row.Item).X, 2)).Distinct());
        Assert.Single(fields.Select(row => Math.Round(row.Title.TranslatePoint(default, row.Item).X, 2)).Distinct());

        // Znak ma zawsze 26×26 i leży w polu (nic nie wystaje ani nie jest rozciągnięte).
        Assert.All(fields, row =>
        {
            var image = Named(row.Item, "IconImage");
            Assert.Equal(new Size(26, 26), image.RenderSize);
            Assert.Equal(Stretch.Uniform, Assert.IsType<ImageBrush>(((Border)image).Background).Stretch);
            Assert.Equal(new Point(2, 2), image.TranslatePoint(default, row.Field));
        });
    });

    [Fact]
    public void Row_IconAlignedWithCheckBox() => MainViewModelTests.RunOnSta(() =>
    {
        var list = LoadList(SampleRows());
        var heights = new HashSet<double>();
        foreach (var item in Items(list).Where(item => ((InstallRowViewModel)item.DataContext).IsSelectable))
        {
            var field = Named(item, "IconField");
            var box = Descendants(item).OfType<CheckBox>().Single();
            var fieldCenter = field.TranslatePoint(new Point(0, field.ActualHeight / 2), item).Y;
            var boxCenter = box.TranslatePoint(new Point(0, box.ActualHeight / 2), item).Y;
            Assert.InRange(Math.Abs(fieldCenter - boxCenter), 0, 0.5);
            heights.Add(Math.Round(item.ActualHeight));
        }

        Assert.True(heights.Count >= 3, "Test ma obejmować wiersze o różnej liczbie linii.");
    });

    /// <summary>Widoczna jest dokładnie jedna rzecz: ikona, litera albo znak biblioteki.</summary>
    [Fact]
    public void Row_ShowsExactlyOneMark() => MainViewModelTests.RunOnSta(() =>
    {
        foreach (var item in Items(LoadList(SampleRows())))
        {
            var row = (InstallRowViewModel)item.DataContext;
            Assert.Equal(row.UsesMonogram, Named(item, "IconMonogram").IsVisibleInTree());
            Assert.Equal(row.UsesLibraryIcon, Named(item, "IconLibrary").IsVisibleInTree());
            Assert.Equal(row.HasIcon, ((ImageBrush)((Border)Named(item, "IconImage")).Background).ImageSource is not null);
            Assert.Equal(1, new[] { row.HasIcon, row.UsesMonogram, row.UsesLibraryIcon }.Count(shown => shown));
            Assert.Equal(row.Monogram, ((MonogramText)Named(item, "IconMonogram")).Text);
        }
    });

    /// <summary>Ikona jest ozdobą: nazwę programu czytnik ekranu ma już z wiersza, więc w polu ikony nie ma nic do odczytania.</summary>
    [Fact]
    public void Row_IconAddsNoAutomationElement() => MainViewModelTests.RunOnSta(() =>
    {
        var list = LoadList(SampleRows());
        foreach (var item in Items(list))
        {
            var field = Named(item, "IconField");
            Assert.All(new DependencyObject[] { field }.Concat(Descendants(field)).OfType<UIElement>(),
                element => Assert.Null(UIElementAutomationPeer.CreatePeerForElement(element)));
        }

        var children = UIElementAutomationPeer.CreatePeerForElement(list).GetChildren().SelectMany(row => row.GetChildren() ?? new List<AutomationPeer>()).ToList();
        Assert.NotEmpty(children);
        Assert.All(children, child => Assert.Contains(child.GetAutomationControlType(), new[] { AutomationControlType.CheckBox, AutomationControlType.Text }));
    });

    /// <summary>Zmiana motywu przy otwartej stronie od razu daje albo zabiera podkładkę.</summary>
    [Fact]
    public void Plate_FollowsThemeLive() => MainViewModelTests.RunOnSta(() =>
    {
        var list = LoadList(new List<InstallRowViewModel> { Row("install.teamviewer"), Row("install.chrome") });
        var items = Items(list);
        Color Plate(int index) => ((SolidColorBrush)((Border)Named(items[index], "IconPlate")).Background).Color;

        AppIcons.ApplyPlates(list.Resources, darkContent: true);
        Assert.Equal(Color.FromRgb(0xF3, 0xF3, 0xF3), Plate(0));
        Assert.Equal(0, Plate(1).A);

        AppIcons.ApplyPlates(list.Resources, darkContent: false);
        Assert.Equal(0, Plate(0).A);
        Assert.Equal(0, Plate(1).A);
    });

    [Theory]
    [InlineData(ApplicationTheme.Dark, 0xFF, true)]
    [InlineData(ApplicationTheme.Light, 0x00, false)]
    [InlineData(ApplicationTheme.HighContrast, 0x00, true)]
    [InlineData(ApplicationTheme.HighContrast, 0xFF, false)]
    public void DarkContent_HighContrastFollowsWindowColor(ApplicationTheme theme, byte window, bool expected)
        => Assert.Equal(expected, ThemeController.HasDarkContent(theme, Color.FromRgb(window, window, window)));

    // ---- Szablon wiersza z InstallView.xaml -------------------------------------------------------------------------------------

    /// <summary>Lista z prawdziwym szablonem wiersza i stylem kontenera strony (całego widoku nie da się tu utworzyć bez zasobów aplikacji).</summary>
    private static ListBox LoadList(IReadOnlyList<InstallRowViewModel> rows)
    {
        var view = XDocument.Load(RepoPath("src", "DSOptimizer.App", "Views", "InstallView.xaml")).Root!;
        XNamespace ui = view.GetDefaultNamespace();
        var template = view.Descendants(ui + "DataTemplate").Single(element => (string?)element.Attribute("DataType") == "{x:Type vm:InstallRowViewModel}");
        // Pierwsze użycie Application rejestruje schemat pack:, którego wymaga Source niżej.
        Assert.IsType<ResourceDictionary>(Application.LoadComponent(new Uri("/DSOptimizer;component/Themes/Tokens.xaml", UriKind.Relative)));
        XElement Dictionary(string file) => new(ui + "ResourceDictionary", new XAttribute("Source", $"pack://application:,,,/DSOptimizer;component/Themes/{file}"));
        var host = new XElement(
            ui + "ListBox",
            view.Attributes().Where(attribute => attribute.IsNamespaceDeclaration),
            new XAttribute("Style", "{DynamicResource ItemListBox}"),
            new XElement(
                ui + "ListBox.Resources",
                new XElement(
                    ui + "ResourceDictionary",
                    new XElement(ui + "ResourceDictionary.MergedDictionaries", Dictionary("Tokens.xaml"), Dictionary("Icons.xaml")),
                    new XElement(ui + "BooleanToVisibilityConverter", new XAttribute(X + "Key", "BoolToVisibility")),
                    template)));
        var xaml = host.ToString();
        foreach (var space in new[] { "Gui", "ViewModels", "Views" })
        {
            xaml = xaml.Replace($"clr-namespace:DSOptimizer.App.{space}\"", $"clr-namespace:DSOptimizer.App.{space};assembly=DSOptimizer\"");
        }

        var list = (ListBox)XamlReader.Parse(xaml);
        list.ItemsSource = rows;
        Layout(list);
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);
        Layout(list);
        return list;
    }

    private static void Layout(FrameworkElement element)
    {
        element.Measure(new Size(420, double.PositiveInfinity));
        element.Arrange(new Rect(0, 0, 420, element.DesiredSize.Height));
        element.UpdateLayout();
    }

    private static List<ListBoxItem> Items(ListBox list)
        => Enumerable.Range(0, list.Items.Count).Select(i => (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(i)).ToList();

    private static FrameworkElement Named(DependencyObject root, string name)
        => Descendants(root).OfType<FrameworkElement>().Single(element => element.Name == name);

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
        => Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(root)).Select(i => VisualTreeHelper.GetChild(root, i))
            .SelectMany(child => new[] { child }.Concat(Descendants(child)));
}

internal static class AppIconsTestExtensions
{
    /// <summary>Widoczny według układu (bez okna <c>IsVisible</c> jest zawsze false).</summary>
    public static bool IsVisibleInTree(this FrameworkElement element) => element.Visibility == Visibility.Visible && element.ActualWidth > 0;
}
