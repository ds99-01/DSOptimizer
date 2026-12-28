using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;
using DSOptimizer.Core.Apps;
using DSOptimizer.Core.Autostart;
using DSOptimizer.Core.Gui;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Najwęższe okno (<see cref="GuiLayout.MinWidth"/>) po polsku: tytuł strony z przyciskami i listy „Pokaż”, „Ryzyko” mieszczą się w kolumnie listy.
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
    private const double ButtonIcon = 23;

    // BrandComboBox w Tokens.xaml: wypełnienie 10 + 8 i strzałka 10 (odstęp strzałki z XAML).
    private const double ComboFrame = 28;

    private static readonly double[] PixelsPerDip = [1.0, 1.25, 1.5, 1.75, 2.0];

    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    [Fact]
    public void AppsTitle_FitsNextToButtons() => AssertTitleFits("AppsView.xaml", AppsPageText.PageTitle);

    [Fact]
    public void AutostartTitle_FitsNextToButtons() => AssertTitleFits("AutostartView.xaml", AutostartText.PageTitle);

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

    private static void AssertTitleFits(string view, string title)
    {
        var header = Load("Views", view).Descendants().First(element => (string?)element.Attribute("Style") == "{StaticResource PageTitleText}").Parent!.Parent!;
        var buttons = header.Elements().Where(element => element.Name.LocalName == "Button").ToList();
        Assert.Equal(2, buttons.Count);
        var gaps = buttons.Sum(HorizontalMargin);

        AssertFits(title, scale => gaps + (2 * ButtonFrame) + ButtonIcon
            + Width(title, FontWeights.Bold, 24, scale)
            + Width("Zaznacz sugerowane", FontWeights.SemiBold, 13, scale) + Width("Odśwież listę", FontWeights.SemiBold, 13, scale));
    }

    private static void AssertFits(string what, Func<double, double> needed)
    {
        var content = GuiLayout.MinWidth - GuiLayout.NavCompactWidth - ContentMargins;
        var available = content - GuiLayout.DetailColumnWidth(content) - ListRightMargin;
        var failures = PixelsPerDip.Where(scale => needed(scale) > available)
            .Select(scale => string.Format(CultureInfo.InvariantCulture, "{0} przy {1:0.##}: {2:0.##} > {3:0.##}", what, scale, needed(scale), available))
            .ToList();

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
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
        => new FormattedText(
            text, Polish, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, weight, FontStretches.Normal),
            size, Brushes.Black, null, TextFormattingMode.Display, pixelsPerDip).WidthIncludingTrailingWhitespace;
}
