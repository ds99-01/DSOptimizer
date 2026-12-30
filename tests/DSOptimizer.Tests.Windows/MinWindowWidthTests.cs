using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;
using DSOptimizer.Catalog;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Autostart;
using DSOptimizer.Core.Catalog;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Najwęższe okno (<see cref="GuiLayout.MinWidth"/>), po polsku, a strony kategorii także po angielsku: tytuł strony z przyciskami i listy „Pokaż”, „Ryzyko” mieszczą się w kolumnie listy.
/// Teksty mierzy systemowy Segoe UI, odstępy test czyta z XAML. Dłuższy tekst albo większy odstęp = wielokropek w tytule lub ucięta lista.
/// </summary>
[Trait("Category", "Windows")]
public class MinWindowWidthTests
{
    // MainWindow.xaml: treść okna między menu (56) a krawędzią ma margines 22 z lewej i 16 z prawej, kolumna listy 20 do panelu szczegółów.
    private const double ContentMargins = 22 + 16;
    private const double ListRightMargin = 20;

    // SecondaryButton w Tokens.xaml: wypełnienie 12 + 12, obrys 1 + 1; ikona 16 z odstępem 7.
    private const double ButtonFrame = 26;
    private const double IconSize = 16;
    private const double ButtonIcon = IconSize + 7;

    // BrandComboBox w Tokens.xaml: wypełnienie 10 + 8 i strzałka 10 (odstęp strzałki z XAML).
    private const double ComboFrame = 28;

    private static readonly double[] PixelsPerDip = [1.0, 1.25, 1.5, 1.75, 2.0];

    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    [Fact]
    public void AppsTitle_FitsNextToButtons() => AssertTitleFits("AppsView.xaml", AppsPageText.PageTitle);

    [Fact]
    public void AutostartTitle_FitsNextToButtons() => AssertTitleFits("AutostartView.xaml", AutostartText.PageTitle);

    /// <summary>Strona z sugerowanymi: tytuł obok „Zaznacz sugerowane” i „Odśwież” (w tej szerokości sama ikona) jest w całości.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void PrivacyTitle_FitsNextToButtons(UiLanguage language)
    {
        using (L.Use(language))
        {
            AssertFits("Prywatność i AI", CategoryHeaderWidth(GuiText.CategoryName("privacy")));
        }
    }

    /// <summary>„Wyniki wyszukiwania” zawijają się do dwóch wierszy, więc bez wielokropka musi się zmieścić najdłuższe słowo.</summary>
    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void SearchTitle_LongestWordFits(UiLanguage language)
    {
        using (L.Use(language))
        {
            AssertFits("wyniki", CategoryHeaderWidth(GuiText.SearchTitle.Split(' ').OrderByDescending(word => word.Length).First()));
        }
    }

    /// <summary>
    /// Wiersz ustawień: przy 800 DIP słowo „Sugerowane” zostaje całe, znika tylko słowo ryzyka (próg z XAML), a tytuł ma najwyżej dwa wiersze.
    /// Tak samo przy samym progu, gdzie są jeszcze oba słowa.
    /// </summary>
    [Theory]
    [InlineData(UiLanguage.Polish)]
    [InlineData(UiLanguage.English)]
    public void ItemRow_TitleFitsTwoLinesNextToWords(UiLanguage language)
    {
        var row = Load("MainWindow.xaml").Descendants().Single(element => element.Attributes().Any(a => a.Name.LocalName == "Key" && a.Value == "ItemRowTemplate"));
        var words = row.Descendants().Single(element => element.Attributes().Any(a => a.Name.LocalName == "Name" && a.Value == "RowWords"));
        var narrow = words.Descendants().Single(element => element.Name.LocalName == "DataTrigger");
        var binding = (string?)narrow.Attribute("Binding") ?? string.Empty;
        Assert.Contains("AncestorType=ListBox}, Converter={StaticResource WidthBelow}", binding);
        Assert.Equal("{Binding RowWordsNarrow}", (string?)narrow.Elements().Single().Attribute("Value"));
        var threshold = double.Parse(binding.Substring(binding.LastIndexOf('=') + 1).TrimEnd('}'), CultureInfo.InvariantCulture);

        var list = ListWidth(GuiLayout.MinWidth, GuiLayout.NavCompactWidth);
        Assert.InRange(threshold, list + 1, ListWidth(1229, GuiLayout.NavFullWidth));

        // Krawędź serii 3, margines wiersza 9, odstęp na pasek przewijania 12 (ItemListBox), stałe kolumny z XAML.
        var frame = 3 + 9 + 12 + HorizontalMargin(words)
            + row.Descendants().First(element => element.Name.LocalName == "Grid.ColumnDefinitions").Elements()
                .Select(column => double.TryParse((string?)column.Attribute("Width"), NumberStyles.Float, CultureInfo.InvariantCulture, out var width) ? width : 0).Sum();
        var failures = new List<string>();
        using (L.Use(language))
        {
            foreach (var item in CatalogTranslation.Translate(CatalogLoader.Load(BuiltInCatalog.Sources)).Definitions.Where(item => item.Kind == TweakKind.Tweak))
            {
                foreach (var scale in PixelsPerDip)
                {
                    Check(item, list, ItemFacts.RowWords(item.Suggested, item.Suggested ? RiskLevel.Safe : item.Risk), scale);
                    Check(item, threshold, ItemFacts.RowWords(item.Suggested, item.Risk), scale);
                }
            }
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));

        void Check(TweakDefinition item, double width, string text, double scale)
        {
            var lines = Lines(item.Title, width - frame - Width(text, FontWeights.Normal, 13, scale), scale);
            if (lines > 2)
            {
                failures.Add(string.Format(CultureInfo.InvariantCulture, "{0} przy {1:0.##} i szerokości {2}: {3} wiersze", item.Id, scale, width, lines));
            }
        }
    }

    [Fact]
    public void ShowAndRiskLists_FitUnderSearch()
    {
        var needed = FilterListsWidth();
        AssertFits("listy", needed);

        // Laptop 1366×768 (okno 1229, pełne menu): obok list zostałoby na wyszukiwarkę ok. 160 px, z obciętą podpowiedzią, więc listy stoją pod nią.
        var content = 1229 - GuiLayout.NavFullWidth - ContentMargins;
        var row = content - GuiLayout.DetailColumnWidth(content) - ListRightMargin;
        Assert.All(PixelsPerDip, scale => Assert.True(GuiLayout.SearchFiltersWrap(row, needed(scale)), $"Skala {scale}: listy obok wyszukiwarki przy {row}."));
    }

    private static Func<double, double> FilterListsWidth()
    {
        var row = Load("MainWindow.xaml").Descendants().Single(element => element.Name.LocalName == "SearchFilterRow");
        var gaps = row.Elements().Where(element => element.Name.LocalName == "StackPanel")
            .SelectMany(group => new[] { group }.Concat(group.Elements().Where(element => element.Name.LocalName == "TextBlock")))
            .Sum(HorizontalMargin);
        var arrow = Load("Themes", "Tokens.xaml").Descendants().Single(element => element.Attributes().Any(a => a.Name.LocalName == "Name" && a.Value == "Arrow"));
        gaps += 2 * HorizontalMargin(arrow);

        return scale => gaps + (2 * ComboFrame)
            + Width(GuiText.ShowLabel, FontWeights.Normal, 13, scale) + Widest(new[] { ShowFilter.All, ShowFilter.NotApplied, ShowFilter.Applied, ShowFilter.Selected }.Select(GuiText.ShowFilterName), scale)
            + Width("Ryzyko", FontWeights.Normal, 13, scale) + Widest(new[] { RiskFilter.All, RiskFilter.NoExperimental, RiskFilter.SafeOnly }.Select(GuiText.RiskFilterName), scale);
    }

    /// <summary>Nagłówek strony kategorii w najwęższym oknie: tytuł, „Zaznacz sugerowane” i „Odśwież” jako sama ikona (próg z XAML).</summary>
    private static Func<double, double> CategoryHeaderWidth(string title)
    {
        var header = Load("MainWindow.xaml").Descendants().First(element => (string?)element.Attribute("Style") == "{StaticResource PageTitleText}").Parent!.Parent!;
        var buttons = header.Descendants().Where(element => element.Name.LocalName == "Button").ToList();
        Assert.Equal(2, buttons.Count);
        var refresh = Assert.Single(buttons, button => button.Attributes().Any(a => a.Name.LocalName == "Name" && a.Value == "RefreshStateButton"));
        Assert.Equal("{l:T 'Odśwież'}", (string?)refresh.Attribute("AutomationProperties.Name"));
        var narrow = refresh.Descendants().Single(element => element.Name.LocalName == "DataTrigger");
        Assert.Contains("WidthBelow", (string?)narrow.Attribute("Binding"));
        Assert.Contains("ConverterParameter=450", (string?)narrow.Attribute("Binding"));
        Assert.Equal(string.Empty, (string?)narrow.Elements().Single().Attribute("Value"));
        var gaps = HorizontalMargin(buttons[0].Parent!) + buttons.Sum(HorizontalMargin);

        return scale => gaps + (2 * ButtonFrame) + IconSize
            + Width(title, FontWeights.Bold, 24, scale) + Width(L.T("Zaznacz sugerowane"), FontWeights.SemiBold, 13, scale);
    }

    private static void AssertTitleFits(string view, string title)
    {
        var header = Load("Views", view).Descendants().First(element => (string?)element.Attribute("Style") == "{StaticResource PageTitleText}").Parent!.Parent!;
        var buttons = header.Elements().Where(element => element.Name.LocalName == "Button").ToList();
        Assert.Equal(2, buttons.Count);
        var gaps = buttons.Sum(HorizontalMargin);

        AssertFits(title, scale => gaps + (2 * ButtonFrame) + ButtonIcon
            + Width(title, FontWeights.Bold, 24, scale)
            + Width("Zaznacz sugerowane", FontWeights.SemiBold, 13, scale) + Width("Odśwież", FontWeights.SemiBold, 13, scale));
    }

    private static void AssertFits(string what, Func<double, double> needed)
    {
        var available = ListWidth(GuiLayout.MinWidth, GuiLayout.NavCompactWidth);
        var failures = PixelsPerDip.Where(scale => needed(scale) > available)
            .Select(scale => string.Format(CultureInfo.InvariantCulture, "{0} przy {1:0.##}: {2:0.##} > {3:0.##}", what, scale, needed(scale), available))
            .ToList();

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    private static double ListWidth(double window, double nav)
    {
        var content = window - nav - ContentMargins;
        return content - GuiLayout.DetailColumnWidth(content) - ListRightMargin;
    }

    private static XDocument Load(params string[] path)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return XDocument.Load(Path.Combine(new[] { directory!.FullName, "src", "DSOptimizer.App" }.Concat(path).ToArray()));
    }

    private static double HorizontalMargin(XElement element)
    {
        var margin = ((string?)element.Attribute("Margin") ?? "0,0,0,0").Split(',').Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        return margin[0] + margin[2];
    }

    private static double Widest(IEnumerable<string> options, double pixelsPerDip)
        => options.Max(option => Width(option, FontWeights.Normal, 13, pixelsPerDip));

    private static double Width(string text, FontWeight weight, double size, double pixelsPerDip)
        => Formatted(text, weight, size, pixelsPerDip).WidthIncludingTrailingWhitespace;

    private static int Lines(string title, double width, double pixelsPerDip)
    {
        var text = Formatted(title, FontWeights.Normal, 15, pixelsPerDip);
        var line = text.Height;
        text.MaxTextWidth = width;
        return (int)Math.Round(text.Height / line);
    }

    private static FormattedText Formatted(string text, FontWeight weight, double size, double pixelsPerDip)
        => new(
            text, Polish, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal),
            size, Brushes.Black, null, TextFormattingMode.Display, pixelsPerDip);
}
