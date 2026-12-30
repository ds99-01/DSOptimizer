using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml.Linq;
using DSOptimizer.App.ViewModels;
using DSOptimizer.Core.Gui;
using DSOptimizer.Core.Localization;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Windows.Support;
using Xunit;

namespace DSOptimizer.Tests.Windows;

/// <summary>
/// Potwierdzenie serii ustawień: „Przeczytaj przed…” z ostrzeżeniami, „Pozostałe” jako same tytuły i rozwijanie szczegółów.
/// Szablony wierszy są wycięte z SeriesWindow.xaml i tworzą prawdziwe kontrolki; okno się nie otwiera, prawdziwej myszy test nie rusza.
/// </summary>
[Trait("Category", "Windows")]
public class SeriesWindowViewModelSectionsTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly SeriesItem Harmful = Item("harmful", RiskLevel.Caution, readFirst: true, warnings: ["Szkoda pierwsza.", "Szkoda druga."], notes: ["Uwaga obok szkody."]);

    private static readonly SeriesItem Risky = Item("risky", RiskLevel.Experimental, readFirst: true, warnings: [], notes: ["Uwaga bez szkody."]);

    private static readonly SeriesItem Plain = Item("plain", RiskLevel.Safe, readFirst: false, warnings: [], notes: ["Uwaga zwykła."]);

    private static SeriesItem Item(string id, RiskLevel risk, bool readFirst, string[] warnings, string[] notes)
        => new(id, "Tytuł " + id, risk, "Opis " + id + ".", notes, warnings, new[] { new SeriesFact("Gdzie", "HKLM " + id), new SeriesFact("Zmiana", "0 na 1") }) { ReadFirst = readFirst, OwnFacts = new[] { "Zadziała później: " + id + "." } };

    private static SeriesWindowViewModel Create(GuiOperation operation, bool sections, params SeriesItem[] items)
        => new(new SeriesConfirmation(operation, "t", "s", Array.Empty<SeriesFact>(), items, "p", false) { HasSections = sections }, null, null, null, new FixedClock());

    [Fact]
    public void Sections_SplitItems_InOrder()
    {
        var vm = Create(GuiOperation.Apply, true, Plain, Harmful, Plain with { Id = "p2", Title = "Drugi" }, Risky);

        Assert.True(vm.ShowsSections);
        Assert.False(vm.ShowsItemList);
        Assert.Equal(new[] { "Tytuł harmful", "Tytuł risky" }, vm.ReadFirstItems.Select(item => item.Title));
        Assert.Equal(new[] { "Tytuł plain", "Drugi" }, vm.OtherItems.Select(item => item.Title));
        Assert.Equal("Przeczytaj przed zastosowaniem (2)", vm.ReadFirstTitle);
        Assert.Equal("Pozostałe (2)", vm.OthersTitle);
        Assert.Equal(new[] { "Ostrożnie", "Eksperymentalne" }, vm.ReadFirstItems.Select(item => item.RiskText));
    }

    [Fact]
    public void Sections_Undo_AndEmptySectionHasNoTitle()
    {
        var harmful = Create(GuiOperation.Undo, true, Harmful);
        var plain = Create(GuiOperation.Undo, true, Plain);

        Assert.Equal("Przeczytaj przed cofnięciem (1)", harmful.ReadFirstTitle);
        Assert.Null(harmful.OthersTitle);
        Assert.Null(plain.ReadFirstTitle);
    }

    /// <summary>
    /// Bez „Przeczytaj…” nagłówek „Pozostałe” nie ma do czego się odnosić: znika, lista trzyma odstęp od linii pod faktami, a czytnik ekranu
    /// dostaje jej nazwę z tytułu okna.
    /// </summary>
    [Theory]
    [InlineData(GuiOperation.Apply)]
    [InlineData(GuiOperation.Undo)]
    public void OnlyOthers_NoHeader_ListKeepsSpacingAndName(GuiOperation operation) => MainViewModelTests.RunOnSta(() =>
    {
        var alone = Create(operation, true, Plain);
        var both = Create(operation, true, Harmful, Plain);

        Assert.Null(alone.OthersTitle);
        Assert.Equal("Pozostałe (1)", both.OthersTitle);

        var sections = LoadSections(alone);
        Assert.Equal(new[] { "Tytuł plain" }, Texts(sections));
        var list = OtherList(sections);
        Assert.Equal(new Thickness(0, 10, 0, 0), list.Margin);
        Assert.Equal(Visibility.Collapsed, Find<ItemsControl>(sections).Single(empty => empty.Name == "ReadFirstList").Visibility);
        var peer = UIElementAutomationPeer.CreatePeerForElement(list);
        Assert.Equal("t, s", peer.GetName());
        Assert.Equal(AutomationControlType.Group, peer.GetAutomationControlType());
        Assert.Equal(new[] { "Szczegóły techniczne: Tytuł plain", "Tytuł plain" }, peer.GetChildren().Take(2).Select(child => child.GetName()));

        sections = LoadSections(both);
        Assert.Equal(new[] { both.ReadFirstTitle, "Pozostałe (1)" }, Texts(sections).Where(text => text.EndsWith("(1)", StringComparison.Ordinal)));
        list = OtherList(sections);
        Assert.Equal(new Thickness(0), list.Margin);
        Assert.Equal("Pozostałe (1)", UIElementAutomationPeer.CreatePeerForElement(list).GetName());
    });

    /// <summary>Jedna pozycja, usuwanie, instalacja i autostart zostają przy jednej liście.</summary>
    [Fact]
    public void WithoutSections_OneList()
    {
        var vm = Create(GuiOperation.RemoveApps, false, Plain, Harmful);

        Assert.False(vm.ShowsSections);
        Assert.True(vm.ShowsItemList);
        Assert.Empty(vm.ReadFirstItems);
        Assert.Empty(vm.OtherItems);
        Assert.Null(vm.ReadFirstTitle);
        Assert.Null(vm.OthersTitle);
        Assert.Equal(2, vm.Items.Count);
    }

    [Fact]
    public void Sections_English()
    {
        using (L.Use(UiLanguage.English))
        {
            var apply = Create(GuiOperation.Apply, true, Harmful, Plain);

            Assert.Equal("Read before applying (1)", apply.ReadFirstTitle);
            Assert.Equal("Other items (1)", apply.OthersTitle);
            Assert.Equal("Read before undoing (1)", Create(GuiOperation.Undo, true, Harmful).ReadFirstTitle);
            Assert.Equal("Technical details: Tytuł plain", apply.OtherItems[0].ToggleName);
            Assert.Equal("Caution", apply.ReadFirstItems[0].RiskText);
        }
    }

    /// <summary>
    /// Ostrzeżenia widać bez rozwijania, a każda uwaga pada dokładnie raz: od razu, gdy ostrzeżeń nie ma, inaczej w rozwinięciu.
    /// „Gdzie / Zmiana” i opis są w rozwinięciu każdej pozycji.
    /// </summary>
    [Fact]
    public void Rows_ShowWarningsAtOnce_AndTheRestAfterExpanding() => MainViewModelTests.RunOnSta(() =>
    {
        AssertTexts(Harmful, "ReadFirstTemplate",
            ["Tytuł harmful", "· Ostrożnie", "Szkoda pierwsza.", "Szkoda druga."],
            ["Opis harmful.", "Uwaga obok szkody.", "Zadziała później: harmful.", "Gdzie", "HKLM harmful", "Zmiana", "0 na 1"]);
        AssertTexts(Risky, "ReadFirstTemplate",
            ["Tytuł risky", "· Eksperymentalne", "Uwaga bez szkody."],
            ["Opis risky.", "Zadziała później: risky.", "Gdzie", "HKLM risky", "Zmiana", "0 na 1"]);
        AssertTexts(Plain, "OtherItemTemplate",
            ["Tytuł plain"],
            ["Opis plain.", "Uwaga zwykła.", "Zadziała później: plain.", "Gdzie", "HKLM plain", "Zmiana", "0 na 1"]);
    });

    /// <summary>Opis pokazany od razu nie powtarza się w rozwinięciu.</summary>
    [Fact]
    public void Row_DescriptionFirst_IsShownOnce() => MainViewModelTests.RunOnSta(() => AssertTexts(
        Risky with { Notes = Array.Empty<string>(), DescriptionFirst = true },
        "ReadFirstTemplate",
        ["Tytuł risky", "· Eksperymentalne", "Opis risky."],
        ["Zadziała później: risky.", "Gdzie", "HKLM risky", "Zmiana", "0 na 1"]));

    /// <summary>Jedna pozycja i naprawa: opis, uwagi i ostrzeżenia widać w chwili decyzji, bez rozwijania.</summary>
    [Fact]
    public void SingleItem_ShowsNotesAtOnce() => MainViewModelTests.RunOnSta(() => AssertTexts(
        Harmful with { ReadFirst = false, OwnFacts = Array.Empty<string>() },
        "SeriesItemTemplate",
        ["Tytuł harmful", "Opis harmful.", "Uwaga obok szkody.", "Szkoda pierwsza.", "Szkoda druga."],
        ["Gdzie", "HKLM harmful", "Zmiana", "0 na 1"],
        ignore: "zczegóły techniczne"));

    /// <summary>Czytnik ekranu przy Tabie słyszy ryzyko i to, co widać przy tytule, a stan niesie wzorzec rozwijania.</summary>
    [Fact]
    public void Chevron_TellsRiskWarningsAndState() => MainViewModelTests.RunOnSta(() =>
    {
        Assert.Equal("Ryzyko: ostrożnie. Szkoda pierwsza. Szkoda druga.", Peer(Harmful, "ReadFirstTemplate").GetHelpText());
        Assert.Equal("Ryzyko: eksperymentalne. Uwaga bez szkody.", Peer(Risky, "ReadFirstTemplate").GetHelpText());
        Assert.Equal("Ryzyko: bezpieczne.", Peer(Plain, "OtherItemTemplate").GetHelpText());
        // Cofanie: ryzyko mówi o zastosowaniu i w „Pozostałych” go nie widać, więc czytnik ekranu też go nie słyszy.
        Assert.Equal(string.Empty, new SeriesItemViewModel(Harmful with { ReadFirst = false, Warnings = Array.Empty<string>() }).ToggleHelp);
        using (L.Use(UiLanguage.English))
        {
            Assert.Equal("Risk: caution. Szkoda pierwsza. Szkoda druga.", new SeriesItemViewModel(Harmful).ToggleHelp);
        }

        var peer = Peer(Harmful, "ReadFirstTemplate");
        var expand = Assert.IsAssignableFrom<IExpandCollapseProvider>(peer.GetPattern(PatternInterface.ExpandCollapse));
        Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);

        expand.Collapse();
        Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
        expand.Expand();
        expand.Expand();
        Assert.Equal(ExpandCollapseState.Expanded, expand.ExpandCollapseState);
        expand.Collapse();
        Assert.Equal(ExpandCollapseState.Collapsed, expand.ExpandCollapseState);
    });

    [Theory]
    [InlineData("ReadFirstTemplate")]
    [InlineData("OtherItemTemplate")]
    public void Chevron_IsNamedButtonReachableByTab_AndWholeRowExpands(string template) => MainViewModelTests.RunOnSta(() =>
    {
        var vm = new SeriesItemViewModel(template == "ReadFirstTemplate" ? Harmful : Plain);
        var row = LoadRow(template, vm);
        var button = Assert.Single(Find<Button>(row));
        var peer = UIElementAutomationPeer.CreatePeerForElement(button);

        Assert.True(button.Focusable && button.IsTabStop);
        Assert.Equal("Szczegóły techniczne: " + vm.Title, peer.GetName());
        Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());

        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
        Pump();
        Assert.True(vm.IsExpanded);

        Press(Find<TextBlock>(row).Single(text => text.Text == vm.Title));
        Assert.False(vm.IsExpanded);

        // Klik w przycisk nie może zadziałać drugi raz jako klik w wiersz.
        Press(button);
        Assert.False(vm.IsExpanded);

        Press(Find<Panel>(row).First(panel => panel.Name == "ItemRow"));
        Assert.True(vm.IsExpanded);

        // Klik w rozwiniętą treść jej nie zwija.
        Press(Find<TextBlock>(row).Single(text => text.Text == vm.Summary));
        Assert.True(vm.IsExpanded);
    });

    private static ItemsControl OtherList(DependencyObject sections) => Find<ItemsControl>(sections).Single(list => list.Name == "OtherList");

    /// <summary>Obie sekcje z SeriesWindow.xaml, razem z nagłówkami i odstępami.</summary>
    private static ContentControl LoadSections(SeriesWindowViewModel vm) => LoadRow("Sections", vm);

    private static AutomationPeer Peer(SeriesItem item, string template)
        => UIElementAutomationPeer.CreatePeerForElement(Assert.Single(Find<Button>(LoadRow(template, new SeriesItemViewModel(item)))));

    private static void AssertTexts(SeriesItem item, string template, string[] visible, string[] expanded, string? ignore = null)
    {
        var vm = new SeriesItemViewModel(item);
        var row = LoadRow(template, vm);
        string[] Shown() => Texts(row).Where(text => ignore is null || !text.Contains(ignore)).ToArray();
        Assert.Equal(visible, Shown());

        vm.IsExpanded = true;
        Pump();
        row.UpdateLayout();

        Assert.Equal(visible.Concat(expanded), Shown());
    }

    /// <summary>Teksty, które widać, bez glifu szewronu.</summary>
    private static string[] Texts(DependencyObject row)
        => Find<TextBlock>(row, onlyShown: true).Where(text => text.Text.Length > 0 && text.Text[0] is < '\uE000' or > '\uF8FF').Select(text => text.Text).ToArray();

    private static void Press(UIElement element)
    {
        element.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent });
        Pump();
    }

    private static IEnumerable<T> Find<T>(DependencyObject parent, bool onlyShown = false)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (onlyShown && child is UIElement { Visibility: not Visibility.Visible })
            {
                continue;
            }

            if (child is T match)
            {
                yield return match;
            }

            foreach (var nested in Find<T>(child, onlyShown))
            {
                yield return nested;
            }
        }
    }

    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

    /// <summary>Wiersz z prawdziwych zasobów SeriesWindow.xaml: wszystkie zasoby okna oprócz szablonu kroku (animacje) i stylu krzyżyka.</summary>
    private static ContentControl LoadRow(string template, object item)
    {
        var window = LoadWindow();
        XNamespace ui = window.GetDefaultNamespace();
        var resources = window.Elements().Single(element => element.Name.LocalName == "Window.Resources");
        var dictionary = new XElement(
            ui + "ResourceDictionary",
            window.Attributes().Where(attribute => attribute.IsNamespaceDeclaration),
            new XElement(
                ui + "ResourceDictionary.MergedDictionaries",
                new XElement(ui + "ResourceDictionary", new XAttribute("Source", "pack://application:,,,/DSOptimizer;component/Themes/Tokens.xaml"))),
            resources.Elements().Where(element => (string?)element.Attribute(X + "Key") is not ("StepTemplate" or "SeriesCloseButton")),
            new XElement(
                ui + "DataTemplate",
                new XAttribute(X + "Key", "Sections"),
                window.Descendants().Single(element => element.Name.LocalName == "StackPanel" && ((string?)element.Attribute("Visibility"))?.StartsWith("{Binding ShowsSections,", StringComparison.Ordinal) == true)));
        var xaml = dictionary.ToString();
        foreach (var space in new[] { "Gui", "ViewModels", "Views" })
        {
            xaml = xaml.Replace($"clr-namespace:DSOptimizer.App.{space}\"", $"clr-namespace:DSOptimizer.App.{space};assembly=DSOptimizer\"");
        }

        var row = new ContentControl { Content = item, ContentTemplate = (DataTemplate)((ResourceDictionary)XamlReader.Parse(xaml))[template] };
        var host = new Border { Child = row };
        host.Measure(new Size(560, 600));
        host.Arrange(new Rect(0, 0, 560, 600));
        host.UpdateLayout();
        Pump();
        return row;
    }

    private static XElement LoadWindow()
    {
        var directory = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "DSOptimizer.sln")))
        {
            directory = directory.Parent;
        }

        return XDocument.Load(Path.Combine(directory.FullName, "src", "DSOptimizer.App", "Views", "SeriesWindow.xaml")).Root!;
    }
}
